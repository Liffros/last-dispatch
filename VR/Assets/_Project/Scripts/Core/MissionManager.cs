using System;
using System.Collections.Generic;
using UnityEngine;

namespace FirefighterVR.Core
{
    public sealed class MissionManager : MonoBehaviour
    {
        private enum Order { None, Entry, Rescue, Suppress, Search, Return, Withdraw }
        private readonly List<string> journal = new List<string>();
        private readonly HashSet<EquipmentCard> read = new HashSet<EquipmentCard>();
        private Order order;
        private PowerStatus power;
        public bool PowerDisconnected => power == PowerStatus.Disconnected;
        private FireClass knownClass;
        private EquipmentCard approved, exhausted;
        private bool observed, reported, checkedKit, liquidKnown, rechecked, victimReported, escorting, farChecked;
        private bool playerAtAssembly, partnerAtAssembly, playerOnLanding;
        private bool SearchAfterSuppression => Scenario.rescue && Scenario.Kind != ScenarioKind.Furniture;

        public IReadOnlyList<MissionScenario> Scenarios { get; private set; }
        public MissionScenario Scenario { get; private set; }
        public MissionMode Mode { get; private set; }
        public MissionPhase Phase { get; private set; } = MissionPhase.Menu;
        public bool InMission => Phase == MissionPhase.Active || Phase == MissionPhase.Returning;
        public bool IsAssessment => Mode == MissionMode.Assessment;
        public bool MustReturn => Phase == MissionPhase.Returning;
        public bool Withdrawing => order == Order.Withdraw;
        public bool CommandPending { get; private set; }
        public bool VictimFound { get; private set; }
        public bool EscortingToAssembly => escorting && !VictimSaved;
        public bool VictimSaved { get; private set; }
        public bool FireOut { get; private set; }
        public bool FireKnown => observed;
        public bool FinalReported { get; private set; }
        public int ErrorCount { get; private set; }
        public float Elapsed { get; private set; }
        public float FireProgress { get; private set; }
        public float SmokeLevel => FireOut ? 0f : Withdrawing ? .95f : Mathf.Min(.38f, Elapsed / 360f);
        public string RadioMessage { get; private set; }
        public string Outcome { get; private set; }
        public string Notification { get; private set; }
        public float NotificationUntil { get; private set; }
        public IReadOnlyList<string> Journal => journal;
        public event Action AttemptStarted, AttemptEnded, MenuOpened, RadioReceived;
        public event Action<EquipmentCard> ReplacementIssued;
        public event Action IncidentObserved;
        public event Action<string> TrainingError;

        public void Configure(TextAsset source)
        {
            var data = JsonUtility.FromJson<CalloutCatalog>(source.text);
            Scenarios = data.scenarios;
            EquipmentCard.Stock = data.equipment;
        }

        public void Begin(MissionScenario scenario, MissionMode mode)
        {
            Scenario = scenario;
            Mode = mode;
            Phase = MissionPhase.Active;
            Elapsed = FireProgress = 0f;
            ErrorCount = 0;
            checkedKit = observed = reported = liquidKnown = rechecked = victimReported = escorting = farChecked = false;
            VictimFound = VictimSaved = FireOut = FinalReported = false;
            playerAtAssembly = partnerAtAssembly = false;
            playerOnLanding = true;
            approved = exhausted = null;
            journal.Clear();
            read.Clear();
            Outcome = Notification = string.Empty;
            NotificationUntil = 0f;
            power = scenario.Kind == ScenarioKind.Furniture ? PowerStatus.Disconnected : PowerStatus.Unknown;
            knownClass = FireClass.Unknown;
            SetOrder(Order.Entry, scenario.Kind == ScenarioKind.Furniture
                ? "Вводная по рации. В квартире может быть человек. Питание отключено."
                : "Вводная по рации. Осмотрите квартиру и уточните обстановку.");
            AttemptStarted?.Invoke();
        }

        public void Retry() => Begin(Scenario, Mode);

        public void OpenMenu()
        {
            Phase = MissionPhase.Menu;
            MenuOpened?.Invoke();
        }

        private void Update()
        {
            if (InMission) Elapsed += Time.deltaTime;
        }

        public void UpdateAssembly(bool playerPresent, bool partnerPresent, bool onLanding)
        {
            playerAtAssembly = playerPresent;
            partnerAtAssembly = partnerPresent;
            playerOnLanding = onLanding;
        }

        public void InspectKit()
        {
            if (!InMission || checkedKit || !playerOnLanding) return;
            checkedKit = true;
            Record("Проверен комплект на площадке.");
        }

        public bool HasRead(EquipmentCard card) => read.Contains(card);

        public void ReadCard(EquipmentCard card)
        {
            if (InMission && Scenario.Loadout.ContainsCard(card) && read.Add(card))
                Record("Прочитана карточка «" + card.title + "» (" + card.mark + ").");
        }

        public void InspectFire()
        {
            if (!InMission) return;
            if (Scenario.Kind == ScenarioKind.Withdrawal && !checkedKit)
            {
                Notify("Сначала проверьте комплект на площадке.");
                return;
            }
            if (!observed)
            {
                observed = true;
                if (Scenario.Kind == ScenarioKind.Furniture) knownClass = Scenario.ConfirmedClass;
                Record("Осмотр очага. " + Observation());
            }
            else if (Scenario.Kind == ScenarioKind.Electrical && power == PowerStatus.Disconnected && !rechecked)
            {
                rechecked = true;
                reported = false;
                knownClass = Scenario.ConfirmedClass;
                Record("Повторный осмотр. " + Observation());
            }
            IncidentObserved?.Invoke();
        }

        public void InspectFar()
        {
            if (!InMission || farChecked || !Scenario.rescue || SearchAfterSuppression && (!FireOut || CommandPending)) return;
            farChecked = true;
            Record("Осмотрена комната B.");
            Notify("Комната B отмечена в журнале.");
        }

        public void InspectDecoy()
        {
            if (!InMission || Scenario.Kind != ScenarioKind.Electrical) return;
            const string detail = "В комнате A работает телевизор. Людей здесь не обнаружено.";
            if (!journal.Exists(line => line.EndsWith(detail, StringComparison.Ordinal))) Record(detail);
            Notify(detail);
        }

        public bool InteractWithVictim()
        {
            if (!InMission || !Scenario.rescue || Withdrawing) return false;
            if (SearchAfterSuppression && (!FireOut || CommandPending))
            {
                Notify("Поиск в комнате B пока не назначен.");
                return false;
            }
            InspectFar();
            if (!VictimFound)
            {
                VictimFound = true;
                Record("Обнаружен пострадавший.");
                Notify(IsAssessment ? "Пострадавший обнаружен." : "Пострадавший обнаружен. Откройте рацию.");
                return false;
            }
            if (order != Order.Rescue || CommandPending)
            {
                Notify("Сопровождение требует подтверждённой задачи.");
                return false;
            }
            escorting = true;
            Record("Начато сопровождение.");
            return true;
        }

        public void OnVictimEnteredSafeZone()
        {
            if (!InMission || !escorting || VictimSaved) return;
            VictimSaved = true;
            Record("Пострадавший доставлен в точку сбора.");
            if (Scenario.Kind == ScenarioKind.Furniture)
                SetOrder(Order.Suppress, "Пострадавший в безопасности. Назначаю задачу у очага.");
            else
                AssignReturn();
        }

        public string RadioLabel(RadioAction action) => action switch
        {
            RadioAction.ReportFire => reported ? "Повторить доклад" : "Доложить об очаге",
            RadioAction.IdentifyLiquid => "Запросить вещество и питание",
            RadioAction.CheckPower => "Запросить статус питания",
            RadioAction.ReportVictim => "Доложить о пострадавшем",
            RadioAction.ReportEquipment => "Доложить об ограничении комплекта",
            RadioAction.Acknowledge => "Подтвердить команду",
            RadioAction.FinalReport => "Передать итоговый доклад",
            RadioAction.Replacement => "Запросить замену средства",
            RadioAction.RepeatFacts => "Повторить сведения об обстановке",
            _ => "Продолжить работу вопреки команде"
        };

        public bool CanRadio(RadioAction action)
        {
            if (!InMission) return false;
            if (action == RadioAction.Acknowledge) return CommandPending;
            if (Withdrawing)
                return action == RadioAction.Continue && !CommandPending
                    || action == RadioAction.FinalReport && !CommandPending && playerAtAssembly && partnerAtAssembly;
            if (CommandPending) return false;
            return action switch
            {
                RadioAction.ReportFire => observed && !reported && (Scenario.Kind != ScenarioKind.Spill || liquidKnown),
                RadioAction.IdentifyLiquid => Scenario.Kind == ScenarioKind.Spill && observed && !liquidKnown,
                RadioAction.CheckPower => (Scenario.Kind == ScenarioKind.Electrical || Scenario.Kind == ScenarioKind.Withdrawal)
                    && reported && power == PowerStatus.Unknown,
                RadioAction.ReportVictim => VictimFound && !victimReported,
                RadioAction.ReportEquipment => Scenario.Kind == ScenarioKind.Withdrawal && power == PowerStatus.Live
                    && checkedKit && read.Count == Scenario.loadout.Length,
                RadioAction.Replacement => exhausted != null && order == Order.Suppress,
                RadioAction.RepeatFacts => observed && (liquidKnown || Scenario.Kind == ScenarioKind.Electrical && power == PowerStatus.Disconnected || power == PowerStatus.Live),
                RadioAction.FinalReport => MustReturn && playerAtAssembly && partnerAtAssembly,
                _ => false
            };
        }

        public bool SendRadio(RadioAction action)
        {
            if (!CanRadio(action)) return false;
            switch (action)
            {
                case RadioAction.Acknowledge:
                    CommandPending = false;
                    Record("Команда подтверждена.");
                    break;
                case RadioAction.ReportFire:
                    ReportFire();
                    break;
                case RadioAction.IdentifyLiquid:
                    liquidKnown = true;
                    power = PowerStatus.Disconnected;
                    knownClass = Scenario.ConfirmedClass;
                    Receive("Подтверждено. Дизельное топливо. Питание отключено. Утечка остановлена. Людей в подсобной нет.");
                    break;
                case RadioAction.CheckPower:
                    power = Scenario.power_response == "confirmed_off" ? PowerStatus.Disconnected : PowerStatus.Live;
                    if (power == PowerStatus.Live) knownClass = Scenario.ConfirmedClass;
                    Receive(power == PowerStatus.Disconnected
                        ? "Отключение подтверждено. Осмотрите материал внутри корпуса."
                        : "На щите сохраняется напряжение. Проверьте ограничения выданного комплекта.");
                    break;
                case RadioAction.RepeatFacts:
                    Receive(liquidKnown ? "Дизельное топливо. Питание отключено. Утечка остановлена. Людей в подсобной нет."
                        : power == PowerStatus.Live ? "На щите сохраняется напряжение." : "Отключение подтверждено.");
                    break;
                case RadioAction.ReportVictim:
                    victimReported = true;
                    Record("Передан доклад о пострадавшем.");
                    AssignWork();
                    break;
                case RadioAction.ReportEquipment:
                    RestrictionReported();
                    break;
                case RadioAction.Replacement:
                    var card = exhausted;
                    exhausted = null;
                    SetOrder(Order.Suppress, "Замена выдана на площадке. Подтвердите повторную задачу.");
                    ReplacementIssued?.Invoke(card);
                    break;
                case RadioAction.Continue:
                    Critical("Продолжение работы вопреки подтверждённой команде на выход.");
                    break;
                case RadioAction.FinalReport:
                    FinalReported = true;
                    Record(Withdrawing ? "Итоговый доклад. Щит в коридоре под напряжением. Комната B не осмотрена. Поиск передан."
                        : "Итоговый доклад. " + Scenario.result + ".");
                    Finish(true, Scenario.result + ".");
                    break;
            }
            return true;
        }

        public bool SubmitClassification(FireClass choice)
        {
            if (!CanRadio(RadioAction.ReportFire)) return false;
            Record("Вывод игрока. " + (choice == FireClass.Unknown ? "Данных для определения класса недостаточно." : "Класс " + ClassName(choice) + "."));
            if (choice == knownClass)
            {
                ReportFire();
                return true;
            }
            Critical("Вывод не подтверждён наблюдением и ответами по рации. " + Observation(), false);
            return false;
        }

        public bool SubmitRestriction(bool correct)
        {
            if (!CanRadio(RadioAction.ReportEquipment)) return false;
            if (correct)
            {
                RestrictionReported();
                return true;
            }
            Critical("На щите сохраняется напряжение. В выданном комплекте есть только ОВ / A и ОВП / A B.", false);
            return false;
        }

        private void ReportFire()
        {
            reported = true;
            Record("Передан доклад. " + KnownFacts());
            AssignWork();
        }

        private void AssignWork()
        {
            if (Scenario.Kind == ScenarioKind.Furniture && reported && victimReported && !VictimSaved
                || SearchAfterSuppression && FireOut && victimReported && !VictimSaved)
                SetOrder(Order.Rescue, "Назначаю сопровождение пострадавшего до точки сбора.");
            else if (reported && (Scenario.Kind == ScenarioKind.Spill || Scenario.Kind == ScenarioKind.Electrical && rechecked))
                SetOrder(Order.Suppress, "Назначаю работу у очага. Подтвердите задачу.");
        }

        private void RestrictionReported()
        {
            Record("Под напряжением. В выданном комплекте нет подходящего средства.");
            Phase = MissionPhase.Returning;
            approved = null;
            SetOrder(Order.Withdraw, "Видимость ухудшается. Прекратить работу. Выходите со звеном к точке сбора.");
        }

        public bool IsApproved(EquipmentCard card) => approved == card && InMission && !FireOut && !Withdrawing
            && order == Order.Suppress && !CommandPending && exhausted == null;

        public bool ConfirmApplication(EquipmentCard card, bool prepared)
        {
            if (!InMission || FireOut) return false;
            string reason = ApplicationRestriction(card, prepared);
            if (reason != null)
            {
                Critical(reason);
                return false;
            }
            approved = card;
            Record("Подтверждено применение «" + card.title + "» (" + card.mark + ").");
            return true;
        }

        private string ApplicationRestriction(EquipmentCard card, bool prepared)
        {
            if (Withdrawing) return "Поступила команда на выход. Подача запрещена.";
            if (!observed) return "Очаг ещё не осмотрен.";
            if (power == PowerStatus.Unknown || Scenario.Kind == ScenarioKind.Spill && !liquidKnown)
                return "Нужно уточнение. Сначала получите подтверждение обстановки по рации.";
            if (Scenario.Kind == ScenarioKind.Electrical && !rechecked) return "После отключения требуется повторный осмотр.";
            if (!Scenario.Allows(card))
                return power == PowerStatus.Live ? "Щит под напряжением. У средства нет допуска для заданных условий."
                    : "Выбрано " + card.mark + ". Для этого очага профиль не допущен.";
            if (order != Order.Suppress || CommandPending) return "Задача у очага ещё не получена или не подтверждена.";
            if (!HasRead(card)) return "Откройте карточку и проверьте маркировку выбранного средства.";
            if (!prepared) return "Средство ещё не подготовлено.";
            if (exhausted != null) return "Подача исчерпана. Запросите замену по рации.";
            return null;
        }

        public void CancelApproval() => approved = null;

        public void OnResourceEmpty(EquipmentCard card)
        {
            if (!InMission || FireOut || exhausted != null) return;
            exhausted = card;
            approved = null;
            Record("Ресурс средства «" + card.title + "» исчерпан.");
            Notify("Подача остановлена. Запросите замену по рации.");
        }

        public void SetFireProgress(float progress) => FireProgress = Mathf.Clamp01(progress);

        public void OnFireExtinguished()
        {
            if (!InMission || FireOut) return;
            FireOut = true;
            Record("Горение прекращено.");
            if (SearchAfterSuppression)
                SetOrder(Order.Search, "Проверьте комнату B. Доложите, если обнаружите человека.");
            else
                AssignReturn();
        }

        private void AssignReturn()
        {
            Phase = MissionPhase.Returning;
            SetOrder(Order.Return, "Возвращайтесь со звеном в точку сбора. Передайте итоговый доклад.");
        }

        private void SetOrder(Order next, string message)
        {
            order = next;
            CommandPending = true;
            Receive(message);
        }

        private void Receive(string message)
        {
            RadioMessage = message;
            Record("Рация. " + message);
            RadioReceived?.Invoke();
        }

        private void Critical(string reason, bool clearApproval = true)
        {
            if (clearApproval) approved = null;
            ErrorCount++;
            Record("Ошибка. " + reason);
            if (IsAssessment) Finish(false, reason);
            else TrainingError?.Invoke(reason);
        }

        private void Finish(bool success, string result)
        {
            Phase = success ? MissionPhase.Completed : MissionPhase.Failed;
            Outcome = result;
            AttemptEnded?.Invoke();
        }

        public void Notify(string text)
        {
            Notification = text;
            NotificationUntil = Time.time + 5f;
        }

        private void Record(string line)
        {
            int seconds = Mathf.FloorToInt(Elapsed);
            journal.Add($"{seconds / 60:00}:{seconds % 60:00}  {line}");
        }

        public static string ClassName(FireClass value) => value switch
        {
            FireClass.B => "В",
            FireClass.C => "С",
            FireClass.E => "Е",
            FireClass.A => "А",
            _ => "не установлен"
        };

        public string Observation()
        {
            if (!observed) return "Очаг ещё не осмотрен.";
            return Scenario.Kind switch
            {
                ScenarioKind.Furniture => "Горит деревянный стол в комнате A.",
                ScenarioKind.Spill => liquidKnown ? "Разлив дизельного топлива. Утечка остановлена." : "В подсобной горит разлив. Вещество по виду не установлено.",
                ScenarioKind.Electrical when rechecked => "Тлеет деревянная монтажная панель внутри корпуса.",
                _ => "Дым и очаг внутри корпуса щита в коридоре."
            };
        }

        public string FinalReportText => Withdrawing
            ? "Щит в коридоре остаётся под напряжением. Звено вышло. Дальняя комната не осмотрена. Требуется передать поиск."
            : Scenario.result + ".";

        public string KnownFacts() => Observation() + $"  Питание · {PowerText()}";

        private string PowerText() => power switch
        {
            PowerStatus.Disconnected => "отключено",
            PowerStatus.Live => "под напряжением",
            _ => "не подтверждено"
        };

        public string Goal
        {
            get
            {
                if (!InMission) return "";
                if (IsAssessment) return Withdrawing ? "Выполните команду на выход" : MustReturn ? "Итоговый доклад" : "Оцените обстановку и выполните задачу";
                if (CommandPending) return "Подтвердите команду по рации";
                if (MustReturn) return playerAtAssembly && partnerAtAssembly ? "Передайте итоговый доклад" : "Выйдите со звеном к точке сбора";
                if (Scenario.Kind == ScenarioKind.Withdrawal && !checkedKit) return "Осмотрите выданный комплект";
                if (!observed) return "Осмотрите очаг";
                if (CanRadio(RadioAction.IdentifyLiquid)) return "Уточните вещество и питание по рации";
                if (CanRadio(RadioAction.CheckPower)) return "Уточните питание щита";
                if (Scenario.Kind == ScenarioKind.Electrical && power == PowerStatus.Disconnected && !rechecked) return "Повторно осмотрите щит";
                if (!reported) return "Доложите об очаге";
                if (Scenario.Kind == ScenarioKind.Withdrawal)
                    return CanRadio(RadioAction.ReportEquipment) ? "Доложите об ограничении комплекта" : "Прочитайте обе карточки комплекта";
                if (order == Order.Rescue) return "Сопроводите пострадавшего к площадке";
                if (order == Order.Suppress) return exhausted != null ? "Запросите замену средства" : "Выполните задачу у очага";
                if (!VictimFound) return "Проверьте комнату B";
                return "Доложите о пострадавшем";
            }
        }
    }

    internal static class EquipmentList
    {
        internal static bool ContainsCard(this IReadOnlyList<EquipmentCard> cards, EquipmentCard card)
        {
            for (int i = 0; i < cards.Count; i++)
                if (cards[i] == card) return true;
            return false;
        }
    }
}

