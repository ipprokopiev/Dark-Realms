# Dark Realms · The Shattered Covenant

Първи играем прототип на Act I. Тръгваш от покрайнините на Ravenwatch и търсиш Watchstone сред руините на Valenor.

## Стартиране

- Windows билдът се стартира от `Builds/Windows/Dark Realms.exe`. Остави придружаващите файлове в същата папка.
- За редакция отвори тази папка с **Unity 6.7 LTS (6000.7.0f1)**. Зареди `Assets/_Game/Scenes/Act01/RavenwatchOutskirts.unity` и натисни **Play**.
- За нов Windows билд използвай **File → Build Profiles** със сцената Ravenwatch Outskirts или извикай `DarkRealms.Editor.RavenwatchSceneBuilder.BuildWindows` с `-executeMethod`.

| Управление | Действие |
|---|---|
| Ляв бутон | Движение до посочената точка |
| Колелце | Приближаване и отдалечаване |
| R | Връщане до началната позиция |
| Esc | Изход от Windows версията |

Този стартов етап покрива изследването и придвижването. Героят и теренът използват временни 3D модели от оригинална процедурна геометрия. Анимацията на ходенето е процедурна и следва скоростта на героя. Боят и RPG системите са планирани за следващите етапи.

- [Оригинално задание](Documentation/GDD.md)
- [Архитектура и проверка](Documentation/ARCHITECTURE.md)
