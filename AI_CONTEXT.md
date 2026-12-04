# MechLab VR – Контекст проекта для AI-ассистента

## Общая информация
- **Проект:** MechLab VR – образовательный VR-тренажёр ремонта автомобиля. Сейчас один сценарий: замена передних левых тормозных колодок, восемь шагов.
- **Платформа:** Meta Quest 2 (Android), ПК-VR.
- **Режимы:** хост и до двух участников (выбирает оператор). Реализован режим `Training`; `SessionMode.Exam` объявлен, но не реализован.
- **Стек:** Unity 6.3 LTS (6000.3.10f1, URP, VR Template), XR Interaction Toolkit 3.3.2, XR Hands 1.7.3, OpenXR 1.17, Meta XR SDK 209, Mirror (сеть), Zenject (DI), HTML-отчёты (System.IO).

## Сцены
- `ServerScene` – окно оператора (`ServerUI`), `CustomNetworkManager`, `GameManager`, `ScenarioProvider`, `ServerInstaller`. «Запустить занятие» поднимает хост и аддитивно загружает `ClientScene`.
- `ClientScene` – гараж, XR-риг, планшет `TaskStand` (`DemoTaskSpace`), `BrakeRepairRoute`.
- `ResultsScene` – итог занятия (`SessionResultsView`). XR-риг при переходе переносится в неё из гаража, гараж выгружается.

## Пространства имён SkillForge
- `SkillForge.Core` – интерфейсы (`IEducationModule`, `IWorkContext`, `IValidationService`, `IReportGenerator`), модели (`Intention`, `SessionConfig`, `SessionReport`, `ScenarioData`, `ScenarioStep`, `ScenarioConfig`, `ValidationResult`, `PartState`), `Grading` (формула балла и пороги оценки), инсталлеры Zenject. Часть моделей объявлена в `SkillForge.Core` независимо от папки.
- `SkillForge.Education` – `TrainingSystem`, `ReportGenerator`, `ScenarioProvider`.
- `SkillForge.WorkContexts` – `CarWorkContext`.
- `SkillForge.Validation` – `ValidationService`.
- `SkillForge.Networking` – `CustomNetworkManager`, `GameManager`, `NetworkMessageSender`, `GameNetworkMessage`.
- `SkillForge.UI` – `ServerUI` (панель оператора), `SessionScenes` (загрузка гаража и сцены результатов, перенос XR-рига), `SessionResultsView`. `DebugClientUI` и `SessionEndScreen` лежат на выключенном объекте `UI` в `ClientScene`.
- `SkillForge.VR` – `PlayerController`, `ToolInteractionHandler`, `InteractableObject`.
- `SkillForge.Demo` – `DemoTaskSpace` (планшет, приём сообщений сервера, выбор цели шага), `StepPointer` (стрелка, табличка и обводка цели), `BrakeRepairRoute` (ключ, колодки, суппорт), `TargetOutline`, `DemoComfortVignette`, `DemoWalker` (объект выключен).
- `SkillForge.EditorTools` – `BrakeAssemblyImportFix`.

## Сетевое взаимодействие (Mirror)
- Сервер авторитетен: текущий шаг, проверку действий и состояние деталей хранит только сервер.
- Клиент → сервер (`NetworkMessage`, структуры в глобальном пространстве имён):
  - `IntentionMessage` – действие инструментом; принимается только на шаге `HeldTool`, проверяет `ValidationService`;
  - `StepConfirmMessage` – подтверждение шага `Shortcut` или `TabletButton` с номером шага; сервер сам применяет действие шага, устаревший номер игнорирует;
  - `EndSessionMessage` – досрочное завершение.
- Сервер → клиент:
  - `UpdateUIMessage` – текст, тип ввода, подсказка, `targetId` для указателя, список снятых деталей;
  - `GameNetworkMessage` с `type` = `GameMessageType.SessionState`, `Error` или `Report`.
- Серверные обработчики регистрирует `CustomNetworkManager.OnStartServer`, клиентские – `DemoTaskSpace.Start`. У каждого типа сообщения один клиентский обработчик.
- Клиент отправляет сообщения только через `NetworkMessageSender`.

## Оценка
- `Grading.Score`: `100 × доля выполненных шагов − 10 × число отклонённых действий`, не ниже 0.
- `Grading.GradeFor`: A ≥ 90, B ≥ 75, C ≥ 60, D ≥ 40, иначе F. Те же пороги использует экран результатов и HTML-отчёт.
- Отчёт: `Application.persistentDataPath/Reports/<yyyyMMdd_HHmmss>.html`.

## Паттерны и стиль кода
- Тесты EditMode: `Assets/_Project/Tests/Editor` (сборка Assembly-CSharp-Editor) – `Grading`, `TrainingSystem`, `ValidationService`, `CarWorkContext`.
- Внедрение зависимостей: **Zenject**. `ServerInstaller` в `ServerScene` связывает серверные сервисы. `ClientInstaller` в `ClientScene` сейчас ничего не внедряет: на клиенте нет `[Inject]`.
- View получают данные сообщениями Mirror и не содержат логику шага.
- Именование: **Microsoft C# Coding Conventions**:
  - Интерфейсы: `I` префикс (IEducationModule, IWorkContext).
  - Классы/методы/свойства: PascalCase.
  - Приватные поля: `_camelCase`.
  - Параметры/локальные переменные: camelCase.
  - Пространства имён: PascalCase (SkillForge.Core, SkillForge.Education).
- Придерживайся строгой типизации, избегай `FindObjectOfType`, используй DI или ссылки из инспектора.

## Ключевые интерфейсы
```csharp
// IEducationModule – ход занятия и отчёт
public interface IEducationModule
{
    int CurrentStepIndex { get; }
    void Initialize(ScenarioConfig config);
    ScenarioStep GetCurrentStep();
    void OnActionLogged(Intention intent, bool success, string errorCode);
    void MarkCurrentStepCompleted();
    void AdvanceStep();
    bool AllStepsCompleted();
    SessionReport GenerateReport();
}

// IWorkContext – состояние объекта ремонта
public interface IWorkContext
{
    void ApplyAction(Intention intent);
    string[] GetRemovedTargetIds();
    void ResetState();
}

// IValidationService – проверка действия инструментом
public interface IValidationService
{
    ValidationResult Validate(Intention intent, ScenarioStep currentStep);
}

// IReportGenerator – сохраняет HTML-отчёт и возвращает путь к файлу
public interface IReportGenerator
{
    string Generate(SessionReport report);
}
```
