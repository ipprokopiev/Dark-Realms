# Core Prototype

Unity 6.7 LTS (6000.7.0f1), URP 17.7.0, Cinemachine 6.7.0, Input System 6.7.0, AI Navigation 2.0.17 и Test Framework 1.9.0. Точните зависимости са в `Packages/manifest.json` и `Packages/packages-lock.json`.

| Компонент | Отговорност |
|---|---|
| `PlayerMotor` | Включва агента, след като сцената регистрира NavMesh. Проектира целта върху NavMesh, приема само пълни маршрути и връща героя до началната позиция. |
| `MovementSettings` | ScriptableObject с параметрите за движение и навигация на Ironborn. |
| `ClickNavigation` | Чете мишката, изчислява посочената позиция, показва маркер и управлява мащаба на Cinemachine камерата. |
| `LocomotionPose` | Задвижва временния модел според скоростта на героя. |
| `WatchstoneRoute` | Отчита разстоянието до Watchstone и регистрира откриването му. |
| `ExplorationHud` | Показва целта и разстоянието чрез UI Toolkit. |
| `RavenwatchSceneBuilder` | Editor инструмент за създаване на сцената, NavMesh и Windows билд. |
| `RavenwatchEnvironment` | Геометрия и оформление на тестовата територия. |

Сцената и NavMesh данните са записани в проекта. При ръчна редакция на препятствията обнови NavMesh от компонента `NavMeshSurface` в сцената. **Dark Realms → Create Ravenwatch Prototype** генерира сцената отново и заменя ръчните промени по нея.

## Проверка

Отвори **Window → General → Test Runner → PlayMode** и стартирай тестовете. Те проверяват движение с мишката, следене от камерата, връщане до началото, маршрут около цистерната, обновяване на HUD и отхвърляне на недостижима цел.
