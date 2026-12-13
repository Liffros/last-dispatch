using UnityEngine;
using UnityEngine.UI;
using FirefighterVR.Core;
using FirefighterVR.Interactions;

namespace FirefighterVR.UI
{
    public sealed partial class StationInterface
    {
        private RadioAction pendingDecision;
        private FireExtinguisher applying;
        private string mistake;

        private static readonly RadioAction[] RadioOrder =
        {
            RadioAction.Acknowledge, RadioAction.FinalReport, RadioAction.ReportFire, RadioAction.IdentifyLiquid,
            RadioAction.CheckPower, RadioAction.ReportVictim, RadioAction.ReportEquipment, RadioAction.Replacement, RadioAction.Continue, RadioAction.RepeatFacts
        };

        private void BuildMain()
        {
            if (xr)
            {
                content = Rect(canvas.transform, "Главное меню", -526, -300, 1052, 600, Ink, new Vector2(.5f, .5f));
                Picture(content, "Фон из 2D-пака", art.MenuBackground, 0, 0, 1052, 600);
            }
            else
            {
                var background = Picture(canvas.transform, "Фон из 2D-пака", art.MenuBackground, 0, 0, 1280, 720);
                Fill(background.rectTransform);
                if (art.MenuBackground != null)
                {
                    var aspect = background.gameObject.AddComponent<AspectRatioFitter>();
                    aspect.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                    aspect.aspectRatio = art.MenuBackground.width / (float)art.MenuBackground.height;
                }
                content = Element(canvas.transform, "Главное меню", -532, -292, 1064, 584, new Vector2(.5f, .5f));
            }
            Picture(content, "Эмблема", art.AppIcon, 0, 38, 49, 49);
            TextAt(content, "ТРЕНАЖЁР ПОЖАРНОГО ЗВЕНА", 63, 40, 378, 42, 15, White, true);
            TextAt(content, "Последний", 0, 126, 480, 74, 72, White, true);
            TextAt(content, "выезд", 0, 199, 466, 82, 78, Amber, true);
            TextAt(content, "Оцени обстановку в квартире 04 и выполни задачу со звеном.", 3, 291, 394, 65, 21, Muted);
            ButtonAt("Выбрать сценарий", 0, 386, 346, 58, () => Show(Screen.Select), primary: true, left: true);
            ButtonAt("Управление", 0, 458, 165, 48, OpenControls);
            if (!Application.isEditor) ButtonAt("Выход", 177, 458, 169, 48, Application.Quit);
            if (vrStartupFailed)
            {
                var notice = Rect(content, "Состояние VR", 0, 515, 568, 67, Ink);
                TextAt(notice, "VR недоступен. Игра открылась на мониторе.", 12, 4, 540, 27, 17, Error, true);
                TextAt(notice, "Проверьте подключение шлема и среду OpenXR.", 12, 29, 540, 30, 17, White);
            }
        }

        private void Heading(string section, string title, string detail = "", Color? color = null, Texture2D icon = null)
        {
            var accent = color ?? Amber;
            TextAt(content, section, Inset, 23, 802, 27, 15, accent, true);
            TextAt(content, title, Inset, 58, 810, 62, 46, White, true);
            TextAt(content, detail, Inset, 123, 882, 38, 19, Muted);
            Rect(content, "Разделитель", Inset, 169, 888, 1, Line);
            if (icon != null) Picture(content, "Значок экрана", icon, 860, 51, 52, 52);
        }

        private void BuildSelect()
        {
            Heading("НОВЫЙ ВЫЕЗД", "Выбор сценария", "Квартира 04");
            var icons = new[] { art.Fire, art.Liquid, art.Exit, art.Bolt };
            for (int i = 0; i < mission.Scenarios.Count; i++)
            {
                var scenario = mission.Scenarios[i];
                int x = Inset + (i % 2) * 453;
                int y = 192 + (i / 2) * 123;
                ButtonAt("", x, y, 435, 107, () => { selectedScenario = scenario.Kind; Show(Screen.Mode); });
                Picture(content, "Значок сценария", icons[i], x + 17, y + 31, 44, 44);
                TextAt(content, scenario.id + "  ·  " + scenario.location, x + 78, y + 14, 339, 28, 15, Mint, true);
                string title = scenario.Kind == ScenarioKind.Withdrawal ? "Электрощит · выход по команде" : scenario.title;
                TextAt(content, title, x + 78, y + 44, 337, 46, 23, White, true);
            }
            ButtonAt("Назад", Inset, 501, 179, 51, () => Show(Screen.Main));
        }

        private void BuildMode()
        {
            Heading("РЕЖИМ ПРОХОЖДЕНИЯ", mission.Scenarios[(int)selectedScenario].title);
            ModeTile(Inset, MissionMode.Training, "Обучение", "Цель обновляется по ходу миссии. При ошибке подача блокируется, появляется объяснение и можно повторить действие.", art.Check);
            ModeTile(489, MissionMode.Assessment, "Проверка", "Самостоятельно сделайте выводы перед докладом. Критическая ошибка сразу завершает попытку с разбором.", art.Warning);
            ButtonAt("Назад", Inset, 501, 179, 51, () => Show(Screen.Select));
        }

        private void ModeTile(int x, MissionMode mode, string label, string description, Texture2D icon)
        {
            var tile = Panel(content, label, x, 196, 435, 252, Surface);
            Picture(tile, "Значок режима", icon, 16, 18, 43, 43);
            TextAt(tile, label, 71, 14, 337, 45, 30, White, true);
            TextAt(tile, description, 17, 77, 398, 96, 20, Muted, false, TextAnchor.UpperLeft);
            ButtonAt("Выбрать " + (mode == MissionMode.Training ? "обучение" : "проверку"), x + 17, 379, 401, 51,
                () => { selectedMode = mode; Show(Screen.Briefing); }, primary: mode == MissionMode.Training);
        }

        private void BuildBriefing()
        {
            var scenario = mission.Scenarios[(int)selectedScenario];
            Heading("ИНСТРУКТАЖ", scenario.title, selectedMode == MissionMode.Training ? "Обучение" : "Проверка", icon: art.Radio);
            ObjectiveRow(content, art.Radio, "Вводная", scenario.Kind == ScenarioKind.Furniture
                ? "В квартире 04 задымление. Внутри может быть человек. Питание отключено." : "В квартире 04 задымление. Подтверждённых сведений об очаге и людях пока нет.", Inset, 190);
            var kit = scenario.Loadout;
            string[] labels = new string[kit.Count];
            for (int i = 0; i < kit.Count; i++) labels[i] = kit[i].title + " (" + kit[i].mark + ")";
            ObjectiveRow(content, art.Extinguisher, "Выданный комплект", string.Join("  ·  ", labels), Inset, 275);
            ObjectiveRow(content, art.Exit, "Завершение", "Вернитесь со звеном к точке сбора и передайте итоговый доклад.", Inset, 360);
            ButtonAt("Назад", Inset, 501, 179, 51, () => Show(Screen.Mode));
            ButtonAt("Начать выезд", 635, 501, 289, 51, () => mission.Begin(scenario, selectedMode), primary: true);
        }

        private void ObjectiveRow(Transform parent, Texture2D icon, string title, string detail, int x, int y)
        {
            var row = Panel(parent, title, x, y, 888, 71, Surface);
            Picture(row, "Значок", icon, 13, 13, 45, 45);
            TextAt(row, title, 70, 7, 796, 29, 19, White, true);
            TextAt(row, detail, 70, 34, 796, 30, 18, Muted);
        }

        private int AvailableRadio()
        {
            int flags = 0;
            foreach (var action in RadioOrder)
                if (mission.CanRadio(action)) flags |= 1 << (int)action;
            return flags;
        }

        private RadioAction FirstRadioAction()
        {
            foreach (var action in RadioOrder)
                if (mission.CanRadio(action)) return action;
            return RadioAction.Acknowledge;
        }

        private void SendRadio(RadioAction action)
        {
            if (action == RadioAction.Continue
                || mission.IsAssessment && (action == RadioAction.ReportFire || action == RadioAction.ReportEquipment))
            {
                pendingDecision = action;
                Show(Screen.Decision);
                return;
            }
            if (!mission.SendRadio(action) || screen != Screen.Radio) return;
            if (action == RadioAction.Acknowledge) Show(Screen.None);
            else if (action == RadioAction.CheckPower || action == RadioAction.IdentifyLiquid || action == RadioAction.RepeatFacts) Show(Screen.Facts);
            else Rebuild();
        }

        private void BuildRadio()
        {
            displayedRadio = mission.RadioMessage;
            displayedGoal = mission.Goal;
            displayedOptions = AvailableRadio();
            bool final = mission.CanRadio(RadioAction.FinalReport);
            Heading("СВЯЗЬ СО ЗВЕНОМ", "Рация", mission.Scenario.title, Mint, art.Radio);
            var message = Panel(content, "Входящее сообщение", Inset, 188, 888, 132, Surface);
            Picture(message, "Состояние канала", mission.CommandPending ? art.Warning : art.Check, 18, 16, 34, 34);
            TextAt(message, final ? "ИТОГОВАЯ СВОДКА" : mission.CommandPending ? "КОМАНДА РУКОВОДИТЕЛЯ" : "ПОСЛЕДНЕЕ СООБЩЕНИЕ",
                63, 12, 798, 30, 15, Mint, true);
            TextAt(message, final ? mission.FinalReportText : displayedRadio, 63, 43, 798, 78, 22, White);
            int row = 0;
            foreach (var action in RadioOrder)
            {
                if (!mission.CanRadio(action)) continue;
                var choice = action;
                ButtonAt(mission.RadioLabel(choice), Inset + (row % 2) * 453, 339 + (row / 2) * 53,
                    435, 46, () => SendRadio(choice), primary: row == 0 && choice != RadioAction.Continue, left: true);
                row++;
            }
            ButtonAt("Подтверждённые сведения", Inset, 501, 309, 51, () => Show(Screen.Facts));
            ButtonAt("Закрыть рацию", 690, 501, 234, 51, () => Show(Screen.None), primary: row == 0);
        }

        private void BuildIncident(bool facts)
        {
            Heading(facts ? "ОБСТАНОВКА" : "ОСМОТР ОЧАГА", facts ? "Подтверждённые сведения" : "Наблюдения",
                mission.Scenario.location, Mint, facts ? art.Check : art.Fire);
            var block = Panel(content, "Наблюдения", Inset, 192, 888, 153, Surface);
            TextAt(block, mission.KnownFacts(), 20, 11, 848, 131, 27, White);
            if (facts && mission.FireKnown) TextAt(content, mission.RadioMessage, Inset, 356, 888, 78, 19, Muted);
            ButtonAt("Открыть рацию", Inset, 501, 268, 51, () => Show(Screen.Radio), primary: true);
            ButtonAt("К заданию", 659, 501, 265, 51, () => Show(Screen.None));
        }

        private void BuildDecision()
        {
            if (pendingDecision == RadioAction.Continue)
            {
                Heading("КОМАНДА НА ВЫХОД", "Подтвердите действие", icon: art.Warning);
                TextAt(content, mission.RadioMessage, Inset, 195, 888, 99, 29, White);
                ButtonAt("Выполнять команду", Inset, 501, 435, 51, () => Show(Screen.None), primary: true);
                ButtonAt("Продолжить работу", 489, 501, 435, 51, () => mission.SendRadio(RadioAction.Continue));
                return;
            }

            bool classification = pendingDecision == RadioAction.ReportFire;
            Heading("ДОКЛАД ПО РАЦИИ", classification ? "Оценка очага" : "Ограничение комплекта",
                classification ? "Какой вывод подтверждают сведения?" : "Какое ограничение нужно передать?", icon: art.Radio);
            var facts = Panel(content, "Сведения", Inset, 184, 888, 98, Surface);
            TextAt(facts, mission.KnownFacts(), 17, 12, 854, 73, 21, White);
            if (classification)
            {
                FireClass[] options = { FireClass.A, FireClass.B, FireClass.C, FireClass.E, FireClass.Unknown };
                for (int i = 0; i < options.Length; i++)
                {
                    var choice = options[i];
                    string label = choice == FireClass.Unknown ? "Недостаточно данных" : "Класс " + MissionManager.ClassName(choice);
                    ButtonAt(label, Inset + (i % 2) * 453, 297 + (i / 2) * 57, 435, 49,
                        () => { if (mission.SubmitClassification(choice)) Show(Screen.Radio); }, left: true);
                }
            }
            else
            {
                ButtonAt("В комплекте нет средства с нужным допуском", Inset, 302, 888, 50, () => SubmitRestriction(true), left: true);
                ButtonAt("Подача исчерпана, нужна замена", Inset, 361, 888, 50, () => SubmitRestriction(false), left: true);
                ButtonAt("Статус напряжения пока неизвестен", Inset, 420, 888, 50, () => SubmitRestriction(false), left: true);
            }
            ButtonAt("Назад к рации", Inset, 501, 234, 51, () => Show(Screen.Radio));
        }

        private void SubmitRestriction(bool correct)
        {
            if (mission.SubmitRestriction(correct)) Show(Screen.Radio);
        }

        public void ShowLoadout()
        {
            mission.InspectKit();
            ShowEquipment(mission.Scenario.Loadout[0]);
        }

        private void BuildEquipment()
        {
            Heading("СНАРЯЖЕНИЕ", "Выданный комплект", "Проверьте маркировку перед применением.", icon: art.Extinguisher);
            var kit = mission.Scenario.Loadout;
            for (int i = 0; i < kit.Count; i++)
            {
                var card = kit[i];
                ButtonAt(card.title, Inset, 192 + i * 62, 267, 52,
                    () => ShowEquipment(card), selected: currentCard == card, left: true);
            }
            if (currentCard != null)
            {
                var card = currentCard;
                var plate = Panel(content, "Маркировка", 323, 192, 601, 287, Surface);
                var icon = card.effect == "foam" ? art.Foam : card.effect == "powder" ? art.Powder : art.Liquid;
                Picture(plate, "Значок средства", icon, 17, 17, 50, 50);
                TextAt(plate, card.mark, 81, 15, 492, 56, 33, White, true);
                TextAt(plate, card.agent + "  ·  " + card.Classes, 21, 79, 552, 38, 21, Mint, true);
                Rect(plate, "Разделитель", 20, 123, 553, 1, Line);
                TextAt(plate, card.text, 21, 137, 552, 91, 20, White, false, TextAnchor.UpperLeft);
                if (mission.HasRead(card))
                    TextAt(plate, "Маркировка проверена", 21, 231, 552, 41, 17, Mint, true);
                else
                    ButtonAt("Отметить маркировку прочитанной", 344, 427, 558, 41,
                        () => { mission.ReadCard(card); Rebuild(); }, primary: true, left: true);
            }
            var held = HeldItem();
            if (held != null)
            {
                TextAt(content, "В руках  ·  " + held.Card.title, Inset, 397, 265, 29, 17, Mint, true);
                ButtonAt(held.Prepared ? "Подготовлен" : "Подготовить средство", Inset, 430, 267, 38,
                    () => { held.Prepare(); Rebuild(); }, available: !held.Prepared && held.ChargeFraction > 0f);
            }
            ButtonAt("К заданию", 659, 501, 265, 51, () => Show(Screen.None));
        }

        public void ShowApplication(FireExtinguisher item)
        {
            applying = item;
            Show(Screen.Apply);
        }

        private void BuildApply()
        {
            var card = applying.Card;
            Heading("ПОДТВЕРЖДЕНИЕ ПРИМЕНЕНИЯ", card.title, card.mark + "  ·  " + mission.Scenario.location, icon: art.Extinguisher);
            ObjectiveRow(content, art.Check, "Обстановка", mission.KnownFacts(), Inset, 190);
            ObjectiveRow(content, art.Extinguisher, "Состояние средства",
                (mission.HasRead(card) ? "Маркировка проверена" : "Маркировка не отмечена") + "  ·  "
                + (applying.Prepared ? "Подготовлено" : "Чека установлена"), Inset, 271);
            if (!mission.IsAssessment) TextAt(content, "После подтверждения удерживайте подачу у очага.", Inset, 369, 888, 41, 19, Muted);
            ButtonAt("Отмена", Inset, 501, 242, 51, () => Show(Screen.None));
            ButtonAt("Подтвердить применение", 585, 501, 339, 51,
                () => { if (applying.Confirm()) Show(Screen.None); else if (screen == Screen.Apply) Show(Screen.None); }, primary: true);
        }

        private void BuildMistake()
        {
            Heading("ОБУЧЕНИЕ", "Действие остановлено", "Попытка продолжается", Amber, art.Warning);
            var reason = Panel(content, "Причина", Inset, 192, 888, 169, Surface);
            TextAt(reason, mistake, 20, 13, 848, 141, 27, White);
            ButtonAt("К задаче", Inset, 501, 256, 51, () => Show(Screen.None), primary: true);
            ButtonAt("Открыть комплект", 625, 501, 299, 51, () => ShowEquipment(HeldCard() ?? mission.Scenario.Loadout[0]));
        }

        private void BuildPause()
        {
            Heading("ПАУЗА", "Задание приостановлено", icon: art.Clock);
            ObjectiveRow(content, art.Radio, "Текущая цель", mission.Goal, Inset, 199);
            ButtonAt("Продолжить", Inset, 358, 428, 61, () => Show(Screen.None), primary: true);
            ButtonAt("Управление", 482, 358, 442, 61, OpenControls);
            ButtonAt("Начать заново", Inset, 442, 428, 55, mission.Retry);
            ButtonAt("В главное меню", 482, 442, 442, 55, mission.OpenMenu);
        }

        private void BuildControls()
        {
            Heading("УПРАВЛЕНИЕ", "Основные действия", icon: art.Move);
            var pc = Panel(content, "ПК", Inset, 191, 434, 284, Surface);
            var vr = Panel(content, "VR", 490, 191, 434, 284, Surface);
            TextAt(pc, "Клавиатура и мышь", 18, 10, 392, 42, 25, White, true);
            TextAt(vr, "Контроллеры OpenXR", 18, 10, 392, 42, 25, White, true);
            TextAt(pc, "WASD  ·  Ходьба\nМышь  ·  Обзор\nF  ·  Осмотреть или взять\nЛКМ  ·  Подтвердить и подать\nПКМ / G  ·  Отпустить\nR / Tab  ·  Рация / комплект\nEsc  ·  Пауза", 18, 60, 395, 211, 20, Muted, false, TextAnchor.UpperLeft);
            TextAt(vr, "Левый стик  ·  Ходьба\nПравый стик  ·  Поворот\nGrip  ·  Взять или отпустить\nTrigger  ·  Осмотр, подтверждение и подача\nA / X  ·  Рация\nB / Y  ·  Комплект\nНажатие стика  ·  Пауза / назад", 18, 60, 395, 211, 20, Muted, false, TextAnchor.UpperLeft);
            VolumeRow("Музыка", 303, true);
            VolumeRow("Эффекты", 625, false);
            ButtonAt("Назад", Inset, 501, 240, 51, () => Show(controlsReturn), primary: true);
        }

        private void VolumeRow(string title, int x, bool score)
        {
            float volume = score ? sound.Music : sound.Effects;
            TextAt(content, $"{title} {volume * 100f:0}%", x, 501, 164, 51, 19, White, true);
            ButtonAt("-", x + 168, 501, 60, 51, () => { sound.Adjust(score, -1); Rebuild(); }, available: volume > .001f);
            ButtonAt("+", x + 236, 501, 60, 51, () => { sound.Adjust(score, 1); Rebuild(); }, available: volume < .999f);
        }

        private void BuildResults()
        {
            bool success = mission.Phase == MissionPhase.Completed;
            string title = success ? mission.Scenario.Kind switch
            {
                ScenarioKind.Spill => "Разлив потушен",
                ScenarioKind.Withdrawal => "Поиск передан",
                _ => "Задание выполнено"
            } : "Проверка не пройдена";
            Heading(journalPage < 0 ? "РЕЗУЛЬТАТ" : "РАЗБОР ПРОХОЖДЕНИЯ", journalPage < 0 ? title : "Журнал решений",
                mission.Scenario.title + "  ·  " + ClockText(Mathf.FloorToInt(mission.Elapsed)), success ? Mint : Error,
                success ? art.Check : art.Warning);

            if (journalPage < 0)
            {
                TextAt(content, mission.Outcome, Inset, 187, 888, 71, 26, White, true);
                if (mission.Scenario.Kind == ScenarioKind.Withdrawal)
                    ResultCell(0, art.Bolt, "Питание", mission.FireKnown ? "Щит осмотрен" : "Щит не осмотрен", success);
                else
                    ResultCell(0, art.Fire, "Очаг", mission.FireOut ? "Ликвидирован" : "Активен", mission.FireOut);
                if (mission.Scenario.rescue)
                    ResultCell(1, art.Person, "Пострадавший", mission.VictimSaved ? "В безопасности" : "Задача открыта", mission.VictimSaved);
                else if (mission.Scenario.Kind == ScenarioKind.Withdrawal)
                    ResultCell(1, art.Person, "Комната B", success ? "Поиск передан" : "Осмотр не завершён", success);
                else
                    ResultCell(1, art.Liquid, "Разлив", mission.FireOut ? "Потушен" : "Активен", mission.FireOut);
                ResultCell(2, art.Radio, "Итоговый доклад", mission.FinalReported ? "Передан" : "Ожидается", mission.FinalReported);
                TextAt(content, mission.KnownFacts(), Inset, 376, 888, 54, 19, White);
                TextAt(content, "Ошибки  ·  " + mission.ErrorCount, Inset, 438, 888, 39, 19, mission.ErrorCount == 0 ? Mint : Error, true);
                ButtonAt("Повторить выезд", Inset, 501, 284, 51, mission.Retry, primary: true);
                ButtonAt("Журнал решений", 338, 501, 284, 51, () => { journalPage = 0; Rebuild(); });
                ButtonAt("В главное меню", 640, 501, 284, 51, mission.OpenMenu);
                return;
            }

            int pages = Mathf.Max(1, (mission.Journal.Count + 2) / 3);
            for (int i = 0; i < 3 && journalPage * 3 + i < mission.Journal.Count; i++)
            {
                var row = Panel(content, "Запись", Inset, 188 + i * 95, 888, 81, Surface);
                TextAt(row, mission.Journal[journalPage * 3 + i], 16, 6, 854, 68, 20, White);
            }
            TextAt(content, $"{journalPage + 1} / {pages}", 539, 501, 98, 52, 20, Muted, true, TextAnchor.MiddleCenter);
            ButtonAt("К результату", Inset, 501, 250, 51, () => { journalPage = -1; Rebuild(); }, primary: true);
            ButtonAt("Назад", 349, 501, 178, 51, () => { journalPage--; Rebuild(); }, available: journalPage > 0);
            ButtonAt("Далее", 648, 501, 276, 51, () => { journalPage++; Rebuild(); }, available: journalPage + 1 < pages);
        }

        private void ResultCell(int index, Texture2D icon, string title, string value, bool accomplished)
        {
            var tile = Panel(content, title, Inset + index * 300, 268, 288, 88, Surface);
            Picture(tile, "Значок цели", icon, 12, 24, 42, 42);
            TextAt(tile, title, 65, 8, 213, 29, 18, Muted, true);
            TextAt(tile, value, 65, 40, 213, 35, 20, accomplished ? Mint : White, true);
        }
    }
}

