using System.Globalization;
using System.Text.Json;
using DarkRealms;

namespace DarkRealmsBalance;

internal sealed class EditorForm : Form
{
    private static readonly Color Ink = Color.FromArgb(230, 226, 218);
    private static readonly Color Surface = Color.FromArgb(35, 38, 42);
    private static readonly Color Background = Color.FromArgb(23, 25, 28);
    private static readonly Color Gold = Color.FromArgb(223, 184, 116);
    private readonly string configPath;
    private readonly string defaultsPath;
    private BalanceProfile profile;
    private BalanceEnemy currentEnemy;
    private bool loading;
    private readonly ComboBox enemies = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 330 };
    private readonly TextBox dropSearch = new() { Width = 190, PlaceholderText = "Търси предмет" };
    private readonly TextBox itemSearch = new() { Width = 250, PlaceholderText = "Търси по име или категория" };
    private readonly CheckBox chosenOnly = new() { AutoSize = true, Text = "Само с шанс над 0%", Checked = true };
    private readonly Label dropTotal = new() { AutoSize = true };
    private readonly Label status = new() { AutoSize = true };
    private readonly DataGridView drops = Grid();
    private readonly CheckBox showActReset = new() { AutoSize = true, Text = "Показвай бутона за нулиране на напредъка по актовете" };
    private readonly TabControl hallTabs = new() { Dock = DockStyle.Fill };
    private readonly List<(DataGridView Grid, BalanceHall[] Halls)> hallGrids = new();
    private readonly DataGridView chestDrops = Grid();
    private readonly TextBox chestSearch = new() { Width = 250, PlaceholderText = "Търси предмет или категория" };
    private readonly Label chestTotals = new() { AutoSize = true };
    private readonly NumericUpDown respawnSeconds = Number(0, 3600, 2), respawnDistance = Number(0, 100, 2);
    private readonly NumericUpDown attackClickRadius = Number(0, 4, 2);
    private readonly DataGridView bossMoves = Grid();
    private readonly NumericUpDown enemyHealth = Number(1, 100000), enemyDamage = Number(0, 10000), enemySpeed = Number(0, 30, 2);
    private readonly DataGridView items = Grid();
    private readonly DataGridView heroes = Grid();
    private readonly DataGridView skills = Grid();
    private readonly NumericUpDown xp = Number(0, 100000), magic = Number(0, 100), rare = Number(0, 100), affix = Number(1, 100);
    private readonly NumericUpDown potionChance = Number(-1, 100), life = Number(1, 100), mana = Number(1, 100);
    private readonly NumericUpDown cooldown = Number(0, 60, 2), reach = Number(.5m, 15, 2);
    private readonly NumericUpDown experience = Number(0, 500), gold = Number(0, 10000);

    internal EditorForm(string directory)
    {
        configPath = Path.Combine(directory, BalanceProfile.FileName);
        defaultsPath = Path.Combine(directory, BalanceProfile.DefaultsFileName);
        Text = "Dark Realms · Редактор на баланса";
        Size = new Size(1080, 710);
        MinimumSize = new Size(870, 560);
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Segoe UI", 10);
        BackColor = Background;
        ForeColor = Ink;

        var tabs = new TabControl { Dock = DockStyle.Fill };
        tabs.TabPages.Add(Page("Врагове и босове", DropPanel()));
        tabs.TabPages.Add(Page("Предмети", ItemPanel()));
        tabs.TabPages.Add(Page("Класове", HeroPanel()));
        tabs.TabPages.Add(Page("Умения", SkillPanel()));
        tabs.TabPages.Add(Page("Системни настройки", SystemPanel()));
        tabs.TabPages.Add(Page("Бойни зали", Stacked(hallTabs,
            Label($"Задай броя от всеки вид по зали. Нула оставя вида извън залата. До {BalanceProfile.HallCapacity} врагове общо на зала."))));
        tabs.TabPages.Add(Page("Тайни сандъци", Stacked(chestDrops, Flow(chestSearch),
            Label("Всяка колона е процент за съответния сандък. Остатъкът до 100% е шансът сандъкът да е празен."),
            chestTotals)));
        var toolbar = Flow();
        var save = Button("Запази настройките", Save, accent: true);
        toolbar.Controls.Add(save);
        toolbar.Controls.Add(Button("Прочети файла отново", () => LoadFromDisk(false)));
        toolbar.Controls.Add(Button("Зареди началните стойности", () => LoadFromDisk(true)));
        var footer = Flow(status);
        status.ForeColor = Gold;

        var shell = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 1, RowCount = 3 };
        shell.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        shell.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        shell.Controls.Add(toolbar, 0, 0);
        shell.Controls.Add(tabs, 0, 1);
        shell.Controls.Add(footer, 0, 2);
        Controls.Add(shell);

        enemies.SelectedIndexChanged += (_, _) => ChangeEnemy();
        chosenOnly.CheckedChanged += (_, _) => FilterDrops();
        dropSearch.TextChanged += (_, _) => FilterDrops();
        itemSearch.TextChanged += (_, _) => Filter(items, itemSearch.Text);
        drops.CellEndEdit += (_, _) => UpdateDropTotal();
        chestSearch.TextChanged += (_, _) => Filter(chestDrops, chestSearch.Text);
        chestDrops.CellEndEdit += (_, _) => UpdateChestTotals();
        LoadFromDisk(false);
    }

    private Control DropPanel()
    {
        drops.Columns.Add(Column("Предмет", true, 180));
        drops.Columns.Add(Column("Категория", true, 105));
        drops.Columns.Add(Column("Шанс при смърт (%)", false, 175));
        var enemyTabs = new TabControl { Dock = DockStyle.Fill };
        enemyTabs.TabPages.Add(Page("Плячка", Stacked(drops, Flow(Field("Базов опит", xp), Field("Магически (%)", magic),
                Field("Редки (%)", rare), Field("Сила на афикса", affix)),
            Flow(dropSearch, chosenOnly), Label("На победа може да падне най-много един предмет. Остатъкът до 100% е шансът да няма предмет."),
            Flow(dropTotal))));
        bossMoves.Columns.Add(Column("Фаза", true, 55));
        bossMoves.Columns.Add(Column("Удар", true, 160));
        bossMoves.Columns.Add(Column("Щета", false, 70));
        bossMoves.Columns.Add(Column("Обсег", false, 75));
        bossMoves.Columns.Add(Column("Размер", false, 75));
        bossMoves.Columns.Add(Column("Подготовка (сек)", false, 110));
        bossMoves.Columns.Add(Column("Възстановяване (сек)", false, 130));
        enemyTabs.TabPages.Add(Page("Силни удари", Stacked(bossMoves,
            Label("Таблицата се попълва при избор на бос. Размерът задава радиуса или половината ширина на удара."))));
        return Stacked(enemyTabs, Flow(Label("Враг"), enemies),
            Flow(Field("Живот", enemyHealth), Field("Базова щета", enemyDamage), Field("Скорост", enemySpeed)));
    }

    private Control HeroPanel()
    {
        heroes.Columns.Add(Column("Клас", true, 150));
        heroes.Columns.Add(Column("Живот", false, 80));
        heroes.Columns.Add(Column("Мана", false, 80));
        heroes.Columns.Add(Column("Базова щета", false, 85));
        heroes.Columns.Add(Column("Скорост", false, 85));
        return Stacked(heroes, Label("Базови стойности на класа. Атрибутите и екипировката добавят бонуси."));
    }

    private Control SkillPanel()
    {
        skills.Columns.Add(Column("Умение", true, 140));
        skills.Columns.Add(Column("Клас", true, 100));
        skills.Columns.Add(Column("Базова щета", false, 85));
        skills.Columns.Add(Column("Мана", false, 70));
        skills.Columns.Add(Column("Презареждане (сек)", false, 115));
        return Stacked(skills, Label("Лечението, защитата и уклоните могат да нанесат щета около героя, ако зададеш щета над 0."));
    }

    private Control ItemPanel()
    {
        items.Columns.Add(Column("Предмет", true, 210));
        items.Columns.Add(Column("Категория", true, 115));
        items.Columns.Add(Column("Щета", false, 72));
        items.Columns.Add(Column("Броня", false, 72));
        items.Columns.Add(Column("Живот", false, 72));
        items.Columns.Add(Column("Реген. / сек", false, 100));
        return Stacked(items, Flow(itemSearch), Label("Стойностите са базови. Бонусите от генерирани афикси се добавят към тях."));
    }

    private Control SystemPanel()
    {
        var panel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(12), AutoScroll = true };
        panel.Controls.Add(Label("Отвари"));
        panel.Controls.Add(Field("Шанс за отвара (%)    −1 = оригиналният ритъм", potionChance));
        panel.Controls.Add(Field("Възстановяване на живот (%)", life));
        panel.Controls.Add(Field("Възстановяване на мана (%)", mana));
        panel.Controls.Add(Field("Пауза между отварите (сек)", cooldown));
        panel.Controls.Add(Label("Награди и вземане на плячка"));
        panel.Controls.Add(Field("Опит от врагове (%)    100 = обичайният опит", experience));
        panel.Controls.Add(Field("Злато директно в кесията на победа", gold));
        panel.Controls.Add(Field("Обсег за вземане на предмет", reach));
        panel.Controls.Add(Field("Радиус за атака около курсора (0 = само пряко попадение)", attackClickRadius));
        panel.Controls.Add(Label("Възраждане на обикновените врагове"));
        panel.Controls.Add(Field("Изчакване след смъртта (сек)", respawnSeconds));
        panel.Controls.Add(Field("Минимално разстояние от героя", respawnDistance));
        panel.Controls.Add(showActReset);
        return panel;
    }

    private void LoadFromDisk(bool defaultsOnly)
    {
        try
        {
            if (!File.Exists(defaultsPath))
                throw new IOException($"Липсва {BalanceProfile.DefaultsFileName}. Отвори редактора от папката на Windows версията.");
            var baseline = Read(defaultsPath);
            var incoming = !defaultsOnly && File.Exists(configPath) ? Read(configPath) : baseline;
            var itemRules = incoming.items.Where(item => item != null).GroupBy(item => item.id)
                .ToDictionary(group => group.Key, group => group.Last());
            var enemyRules = incoming.enemies.Where(enemy => enemy != null).GroupBy(enemy => enemy.id)
                .ToDictionary(group => group.Key, group => group.Last());
            profile = incoming;
            profile.halls = baseline.halls.Select(hall => new BalanceHall
            {
                area = hall.area, name = hall.name, index = hall.index,
                enemies = incoming.halls?.FirstOrDefault(saved => saved?.area == hall.area && saved.index == hall.index)?.enemies
                    ?? hall.enemies
            }).ToArray();
            profile.chests = baseline.chests.Select(chest =>
            {
                var saved = incoming.chests?.FirstOrDefault(entry => entry?.id == chest.id);
                return new BalanceChest { id = chest.id, name = chest.name, drops = saved?.drops ?? chest.drops };
            }).ToArray();
            profile.heroes = baseline.heroes.Select(hero => incoming.heroes?.FirstOrDefault(saved => saved?.id == hero.id) ?? hero).ToArray();
            profile.skills = baseline.skills.Select(skill =>
            {
                var saved = incoming.skills?.FirstOrDefault(entry => entry?.id == skill.id);
                return saved == null ? skill : new BalanceSkill { id = skill.id, name = skill.name, category = skill.category,
                    damage = saved.damage, mana = saved.mana, cooldown = saved.cooldown };
            }).ToArray();
            profile.items = baseline.items.Select(item => itemRules.TryGetValue(item.id, out var saved)
                ? new BalanceItem { id = item.id, name = item.name, slot = item.slot, damage = saved.damage,
                    armor = saved.armor, health = saved.health, regeneration = saved.regeneration } : item).ToArray();
            profile.enemies = baseline.enemies.Select(enemy =>
            {
                if (!enemyRules.TryGetValue(enemy.id, out var saved))
                    return enemy;
                saved.name = enemy.name;
                saved.table = enemy.table;
                if (saved.health <= 0)
                {
                    saved.health = enemy.health;
                    saved.damage = enemy.damage;
                    saved.speed = enemy.speed;
                }
                saved.moves = enemy.moves.Select(move => saved.moves?.FirstOrDefault(existing =>
                    existing != null && existing.phase == move.phase && existing.name == move.name) ?? move).ToArray();
                return saved;
            }).ToArray();
            ShowProfile();
            status.Text = defaultsOnly ? "Началните стойности са заредени в редактора. Запази, за да ги приложиш." : configPath;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        {
            if (profile == null)
                throw;
            Report(exception.Message);
        }
    }

    private static BalanceProfile Read(string path)
    {
        var data = JsonSerializer.Deserialize<BalanceProfile>(File.ReadAllText(path), Program.Json);
        if (data is not { version: 1, items: not null, enemies: not null })
            throw new ArgumentException($"Невалиден файл с настройки: {Path.GetFileName(path)}");
        return data;
    }

    private void ShowProfile()
    {
        loading = true;
        currentEnemy = null;
        BuildHallTabs();
        chestDrops.Rows.Clear();
        chestDrops.Columns.Clear();
        chestDrops.Columns.Add(Column("Предмет", true, 150));
        chestDrops.Columns.Add(Column("Категория", true, 90));
        foreach (var chest in profile.chests)
            chestDrops.Columns.Add(Column(chest.name, false, 120));
        var chestChances = profile.chests.Select(chest => chest.drops.Where(drop => drop?.itemId != null)
            .GroupBy(drop => drop.itemId).ToDictionary(group => group.Key, group => group.Last().basisPoints)).ToArray();
        foreach (var item in profile.items)
        {
            var cells = new object[] { item.name, Category(item.slot) }.Concat(chestChances
                .Select(chances => (object)(chances.GetValueOrDefault(item.id) / 100m))).ToArray();
            chestDrops.Rows[chestDrops.Rows.Add(cells)].Tag = item;
        }
        Filter(chestDrops, chestSearch.Text);
        UpdateChestTotals();
        Set(respawnSeconds, Round(profile.respawnSeconds));
        Set(respawnDistance, Round(profile.respawnDistance));
        Set(attackClickRadius, Round(profile.attackClickRadius));
        showActReset.Checked = profile.showActReset;
        heroes.Rows.Clear();
        foreach (var hero in profile.heroes)
        {
            int row = heroes.Rows.Add(ClassName(hero.id), hero.health, hero.mana, hero.damage, Round(hero.speed));
            heroes.Rows[row].Tag = hero;
        }
        skills.Rows.Clear();
        foreach (var skill in profile.skills)
        {
            int row = skills.Rows.Add(skill.name, ClassName(skill.category), skill.damage, skill.mana, Round(skill.cooldown));
            skills.Rows[row].Tag = skill;
        }
        items.Rows.Clear();
        foreach (var item in profile.items)
        {
            int row = items.Rows.Add(item.name, Category(item.slot), item.damage, item.armor, item.health,
                Math.Round(Finite(item.regeneration), 2));
            items.Rows[row].Tag = item;
        }
        enemies.Items.Clear();
        foreach (var enemy in profile.enemies)
            enemies.Items.Add(new EnemyChoice(enemy, profile.enemies.Count(other => other.name == enemy.name) > 1));
        Set(potionChance, profile.potionDrop); Set(life, profile.lifeRecovery); Set(mana, profile.manaRecovery);
        Set(cooldown, Finite(profile.potionCooldown)); Set(reach, Finite(profile.pickupRange));
        Set(experience, profile.xpPercent); Set(gold, profile.goldPerKill);
        loading = false;
        if (enemies.Items.Count > 0)
            enemies.SelectedIndex = 0;
        Filter(items, itemSearch.Text);
    }

    private void ChangeEnemy()
    {
        if (loading || enemies.SelectedItem is not EnemyChoice choice)
            return;
        try
        {
            CaptureEnemy();
        }
        catch (ArgumentException exception)
        {
            Report(exception.Message);
            loading = true;
            enemies.SelectedItem = enemies.Items.Cast<EnemyChoice>().First(option => option.Rule == currentEnemy);
            loading = false;
            return;
        }

        currentEnemy = choice.Rule;
        Set(enemyHealth, currentEnemy.health); Set(enemyDamage, currentEnemy.damage); Set(enemySpeed, Finite(currentEnemy.speed));
        enemyDamage.Enabled = currentEnemy.moves.Length == 0;
        bossMoves.Rows.Clear();
        foreach (var move in currentEnemy.moves)
        {
            int row = bossMoves.Rows.Add(move.phase, move.name, move.damage, Round(move.reach), Round(move.size),
                Round(move.windup), Round(move.recovery));
            bossMoves.Rows[row].Tag = move.phase;
        }
        Set(xp, currentEnemy.experience); Set(magic, currentEnemy.magicChance);
        Set(rare, currentEnemy.rareChance); Set(affix, currentEnemy.affixPower);
        drops.Rows.Clear();
        var known = (currentEnemy.drops ?? Array.Empty<BalanceDrop>())
            .Where(item => item != null && item.itemId != null).GroupBy(item => item.itemId)
            .ToDictionary(group => group.Key, group => group.Last().basisPoints);
        foreach (var item in profile.items)
        {
            int row = drops.Rows.Add(item.name, Category(item.slot), known.GetValueOrDefault(item.id) / 100m);
            drops.Rows[row].Tag = item;
        }
        if (!known.Values.Any(value => value > 0))
            chosenOnly.Checked = false;
        FilterDrops();
        UpdateDropTotal();
    }

    private void CaptureEnemy()
    {
        if (currentEnemy == null)
            return;
        drops.EndEdit();
        var chances = drops.Rows.Cast<DataGridViewRow>().Select(row => new BalanceDrop
        {
            itemId = ((BalanceItem)row.Tag).id, basisPoints = (int)(ReadNumber(row, 2, 0, 100, 2) * 100)
        }).Where(drop => drop.basisPoints > 0).ToArray();
        if (chances.Sum(drop => drop.basisPoints) > 10000)
            throw new ArgumentException($"{currentEnemy.name} · общият шанс за предмети трябва да е до 100%.");
        if (magic.Value + rare.Value > 100)
            throw new ArgumentException($"{currentEnemy.name} · общият шанс за магически и редки предмети трябва да е до 100%.");
        bossMoves.EndEdit();
        currentEnemy.moves = bossMoves.Rows.Cast<DataGridViewRow>().Select(row => new BalanceBossMove
        {
            phase = (int)row.Tag, name = (string)row.Cells[1].Value,
            damage = (int)ReadNumber(row, 2, 0, 10000, 0),
            reach = (float)ReadNumber(row, 3, .1m, 50, 2),
            size = (float)ReadNumber(row, 4, .05m, 30, 2),
            windup = (float)ReadNumber(row, 5, .05m, 30, 2),
            recovery = (float)ReadNumber(row, 6, .05m, 60, 2)
        }).ToArray();
        currentEnemy.health = (int)enemyHealth.Value;
        currentEnemy.damage = (int)enemyDamage.Value;
        currentEnemy.speed = (float)enemySpeed.Value;
        currentEnemy.drops = chances;
        currentEnemy.experience = (int)xp.Value;
        currentEnemy.magicChance = (int)magic.Value;
        currentEnemy.rareChance = (int)rare.Value;
        currentEnemy.affixPower = (int)affix.Value;
    }

    private void BuildHallTabs()
    {
        foreach (TabPage page in hallTabs.TabPages.Cast<TabPage>().ToArray())
            page.Dispose();
        hallGrids.Clear();
        var enemyTypes = profile.enemies.Where(enemy => enemy.moves is not { Length: > 0 }).ToArray();
        foreach (var dungeon in profile.halls.GroupBy(hall => hall.area))
        {
            var halls = dungeon.OrderBy(hall => hall.index).ToArray();
            var grid = Grid();
            grid.Columns.Add(Column("Вид враг", true, 200));
            foreach (var hall in halls)
                grid.Columns.Add(Column($"Зала {hall.index + 1}", false, 90));
            foreach (var enemy in enemyTypes)
            {
                string label = enemyTypes.Count(other => other.name == enemy.name) > 1
                    ? $"{enemy.name} · {enemy.table}" : enemy.name;
                var cells = new object[] { label }.Concat(halls.Select(hall => (object)hall.enemies
                    .Where(group => group?.id == enemy.id).Sum(group => group.count))).ToArray();
                grid.Rows[grid.Rows.Add(cells)].Tag = enemy.id;
            }
            hallGrids.Add((grid, halls));
            hallTabs.TabPages.Add(Page(halls[0].name, grid));
        }
    }

    private void Save()
    {
        string temporary = configPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            CaptureEnemy();
            foreach (var (grid, halls) in hallGrids)
            {
                grid.EndEdit();
                for (int i = 0; i < halls.Length; i++)
                {
                    int column = i + 1;
                    var groups = grid.Rows.Cast<DataGridViewRow>().Select(row => new BalanceSpawn
                    {
                        id = (string)row.Tag, count = (int)ReadNumber(row, column, 0, BalanceProfile.HallCapacity, 0)
                    }).Where(group => group.count > 0).ToArray();
                    if (groups.Sum(group => group.count) > BalanceProfile.HallCapacity)
                        throw new ArgumentException($"{halls[i].name} · Зала {halls[i].index + 1} допуска до {BalanceProfile.HallCapacity} врагове.");
                    halls[i].enemies = groups;
                }
            }
            chestDrops.EndEdit();
            for (int i = 0; i < profile.chests.Length; i++)
            {
                int column = i + 2;
                var chances = chestDrops.Rows.Cast<DataGridViewRow>().Select(row => new BalanceDrop
                {
                    itemId = ((BalanceItem)row.Tag).id, basisPoints = (int)(ReadNumber(row, column, 0, 100, 2) * 100)
                }).Where(drop => drop.basisPoints > 0).ToArray();
                if (chances.Sum(drop => drop.basisPoints) > 10000)
                    throw new ArgumentException($"{profile.chests[i].name} · общият шанс трябва да е до 100%.");
                profile.chests[i].drops = chances;
            }
            profile.respawnSeconds = (float)respawnSeconds.Value;
            profile.respawnDistance = (float)respawnDistance.Value;
            profile.attackClickRadius = (float)attackClickRadius.Value;
            profile.showActReset = showActReset.Checked;
            heroes.EndEdit();
            foreach (DataGridViewRow row in heroes.Rows)
            {
                var hero = (BalanceHero)row.Tag;
                hero.health = (int)ReadNumber(row, 1, 1, 100000, 0);
                hero.mana = (int)ReadNumber(row, 2, 0, 100000, 0);
                hero.damage = (int)ReadNumber(row, 3, 0, 10000, 0);
                hero.speed = (float)ReadNumber(row, 4, 0, 30, 2);
            }
            skills.EndEdit();
            foreach (DataGridViewRow row in skills.Rows)
            {
                var skill = (BalanceSkill)row.Tag;
                skill.damage = (int)ReadNumber(row, 2, 0, 10000, 0);
                skill.mana = (int)ReadNumber(row, 3, 0, 100000, 0);
                skill.cooldown = (float)ReadNumber(row, 4, 0, 60, 2);
            }
            items.EndEdit();
            foreach (DataGridViewRow row in items.Rows)
            {
                var item = (BalanceItem)row.Tag;
                item.damage = (int)ReadNumber(row, 2, 0, 2000, 0);
                item.armor = (int)ReadNumber(row, 3, 0, 2000, 0);
                item.health = (int)ReadNumber(row, 4, 0, 2000, 0);
                item.regeneration = (float)ReadNumber(row, 5, 0, 100, 2);
            }
            profile.potionDrop = (int)potionChance.Value;
            profile.lifeRecovery = (int)life.Value;
            profile.manaRecovery = (int)mana.Value;
            profile.potionCooldown = (float)cooldown.Value;
            profile.pickupRange = (float)reach.Value;
            profile.xpPercent = (int)experience.Value;
            profile.goldPerKill = (int)gold.Value;
            File.WriteAllText(temporary, JsonSerializer.Serialize(profile, Program.Json));
            File.Move(temporary, configPath, overwrite: true);
            status.Text = "Настройките са запазени. Стартирай играта отново, за да влязат в сила.";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
            if (File.Exists(temporary))
                File.Delete(temporary);
            Report(exception.Message);
        }
    }

    private void FilterDrops() => Filter(drops, dropSearch.Text, row => !chosenOnly.Checked ||
        (TryNumber(row.Cells[2].Value, out decimal chance) && chance > 0));

    private static void Filter(DataGridView grid, string query, Func<DataGridViewRow, bool> include = null)
    {
        grid.CurrentCell = null;
        foreach (DataGridViewRow row in grid.Rows)
            row.Visible = (include == null || include(row)) &&
                (query.Length == 0 || row.Cells.Cast<DataGridViewCell>().Take(2)
                    .Any(cell => Convert.ToString(cell.Value).Contains(query, StringComparison.CurrentCultureIgnoreCase)));
    }

    private void UpdateDropTotal()
    {
        decimal total = drops.Rows.Cast<DataGridViewRow>().Sum(row => TryNumber(row.Cells[2].Value, out var value) &&
            value >= 0 && value <= 100 ? value : 0m);
        dropTotal.Text = total <= 100 ? $"Предмет: {total:0.##}%    Без предмет: {100 - total:0.##}%" : $"Общ шанс: {total:0.##}%   ·   Максимумът е 100%.";
        dropTotal.ForeColor = total <= 100 ? Gold : Color.Salmon;
    }

    private void UpdateChestTotals()
    {
        chestTotals.Text = string.Join(Environment.NewLine, profile.chests.Select((chest, i) =>
        {
            decimal total = chestDrops.Rows.Cast<DataGridViewRow>()
                .Sum(row => TryNumber(row.Cells[i + 2].Value, out var value) ? value : 0m);
            return total <= 100 ? $"{chest.name}   ·   Плячка {total:0.##}%   ·   Празен {100 - total:0.##}%" :
                $"{chest.name}   ·   {total:0.##}% надвишава 100%.";
        }));
        chestTotals.ForeColor = Gold;
    }

    private static decimal ReadNumber(DataGridViewRow row, int column, decimal min, decimal max, int digits)
    {
        if (TryNumber(row.Cells[column].Value, out decimal value) && value >= min && value <= max &&
            value == decimal.Round(value, digits))
            return value;
        throw new ArgumentException($"{row.Cells[0].Value} · {row.Cells[column].OwningColumn.HeaderText}: въведи число от {min} до {max} с до {digits} знака след десетичната запетая.");
    }

    private static bool TryNumber(object value, out decimal number) => decimal.TryParse(
        Convert.ToString(value, CultureInfo.InvariantCulture)?.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint,
        CultureInfo.InvariantCulture, out number);

    private void Report(string message) => MessageBox.Show(this, message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
    private static decimal Finite(float value) => (decimal)Math.Clamp(float.IsFinite(value) ? value : 0f, -10000f, 10000f);
    private static decimal Round(float value) => Math.Round(Finite(value), 2);
    private static void Set(NumericUpDown control, decimal value) => control.Value = Math.Clamp(value, control.Minimum, control.Maximum);
    private static NumericUpDown Number(decimal min, decimal max, int decimals = 0) =>
        new() { Minimum = min, Maximum = max, DecimalPlaces = decimals, Increment = decimals > 0 ? .1m : 1, Width = 88 };
    private static Label Label(string text) => new() { Text = text, AutoSize = true, Margin = new Padding(3, 7, 5, 4) };
    private static Control Field(string title, Control field) => Flow(Label(title), field);
    private static FlowLayoutPanel Flow(params Control[] controls)
    {
        var flow = new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false };
        flow.Controls.AddRange(controls);
        return flow;
    }

    private static TabPage Page(string title, Control content)
    {
        var page = new TabPage(title) { BackColor = Surface, ForeColor = Ink, Padding = new Padding(9) };
        page.Controls.Add(content);
        return page;
    }

    private static Control Stacked(Control grid, params Control[] rows)
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = rows.Length + 1 };
        foreach (var row in rows)
        {
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.Controls.Add(row, 0, layout.RowStyles.Count - 1);
        }
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(grid, 0, rows.Length);
        return layout;
    }

    private static Button Button(string text, Action action, bool accent = false)
    {
        var button = new Button { Text = text, AutoSize = true, FlatStyle = FlatStyle.Flat, Padding = new Padding(8, 3, 8, 3),
            BackColor = accent ? Gold : Surface, ForeColor = accent ? Background : Ink };
        button.FlatAppearance.BorderColor = accent ? Gold : Color.DimGray;
        button.Click += (_, _) => action();
        return button;
    }

    private static DataGridView Grid()
    {
        return new DataGridView
        {
            Dock = DockStyle.Fill, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            AllowUserToAddRows = false, AllowUserToDeleteRows = false, RowHeadersVisible = false,
            BackgroundColor = Background, BorderStyle = BorderStyle.None, GridColor = Color.FromArgb(66, 64, 59),
            RowTemplate = { Height = 32 },
            DefaultCellStyle = { BackColor = Surface, ForeColor = Ink, SelectionBackColor = Color.FromArgb(99, 78, 47) },
            AlternatingRowsDefaultCellStyle = { BackColor = Color.FromArgb(43, 45, 50) },
            ColumnHeadersDefaultCellStyle = { BackColor = Background, ForeColor = Gold }, EnableHeadersVisualStyles = false
        };
    }

    private static DataGridViewColumn Column(string text, bool readOnly, int weight) =>
        new DataGridViewTextBoxColumn { HeaderText = text, ReadOnly = readOnly, FillWeight = weight, SortMode = DataGridViewColumnSortMode.Automatic };

    private static string ClassName(string name) => name switch
    {
        "Warrior" => "Воин", "Sorcerer" => "Магьосник", "Necromancer" => "Некромант", _ => name
    };

    private static string Category(string slot) => slot switch
    {
        "Weapon" => "Оръжие", "Armor" => "Броня", "Shield" => "Щит", "Helmet" => "Каска", "Boots" => "Ботуши",
        "Shoulders" => "Рамене", "Cloak" => "Наметало", "Gloves" => "Ръкавици", "Belt" => "Колан",
        "Amulet" => "Амулет", "Ring" => "Пръстен", _ => slot
    };

    private sealed record EnemyChoice(BalanceEnemy Rule, bool Duplicate)
    {
        public override string ToString() => Duplicate ? $"{Rule.name} · {Rule.table}" : Rule.name;
    }
}
