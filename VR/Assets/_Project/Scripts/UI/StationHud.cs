using UnityEngine;
using UnityEngine.UI;
using TMPro;
using FirefighterVR.Interactions;

namespace FirefighterVR.UI
{
    public sealed partial class StationInterface
    {
        private GameObject desktopHUD;
        private GameObject wristHUD;
        private TMP_Text desktopClock, desktopGoal, desktopTaskType, fireStatus, personStatus, desktopNote, desktopPrompt;
        private TMP_Text desktopEquipment, desktopAction, wristClock, wristGoal, wristDetail;
        private RectTransform notePanel, promptPanel, equipmentPanel, fireGauge;
        private RawImage promptIcon;

        private void BuildDesktopHUD()
        {
            var hud = MakeCanvas("HUD · экран", transform, 10);
            desktopHUD = hud.gameObject;

            var task = Panel(hud.transform, "Текущая цель", 26, 26, 456, 128, Ink);
            Rect(task, "Акцент", 0, 14, 3, 30, Amber);
            desktopTaskType = TextAt(task, "", 17, 10, 420, 23, 14, Amber, true);
            desktopGoal = TextAt(task, "", 17, 34, 425, 49, 24, White, true);
            Picture(task, "Иконка очага", art.Fire, 14, 89, 24, 24);
            fireStatus = TextAt(task, "", 42, 85, 168, 30, 15, Muted);
            Picture(task, "Иконка пострадавшего", art.Person, 222, 89, 24, 24);
            personStatus = TextAt(task, "", 250, 85, 190, 30, 15, Muted);
            Rect(task, "Шкала", 17, 119, 422, 3, Line);
            fireGauge = Rect(task, "Ход тушения", 17, 119, 0, 3, Mint);

            var clock = Panel(hud.transform, "Время", -218, 26, 192, 71, Ink, new Vector2(1f, 1f));
            Picture(clock, "Иконка таймера", art.Clock, 13, 20, 33, 33);
            TextAt(clock, "ПРОШЛО", 52, 7, 125, 22, 13, Muted, true);
            desktopClock = TextAt(clock, "", 52, 28, 125, 34, 32, White, true);
            var keybar = Panel(hud.transform, "Быстрые действия", -345, 109, 319, 41, Ink, new Vector2(1f, 1f));
            TextAt(keybar, "R  Рация     Tab  Комплект     Esc  Пауза", 13, 2, 294, 37, 15, Muted);

            Rect(hud.transform, "Центр", -1, -1, 3, 3, White, new Vector2(.5f, .5f));
            Rect(hud.transform, "Прицел слева", -9, 0, 4, 1, White, new Vector2(.5f, .5f));
            Rect(hud.transform, "Прицел справа", 6, 0, 4, 1, White, new Vector2(.5f, .5f));

            promptPanel = Panel(hud.transform, "Взаимодействие", -240, 53, 480, 49, Ink, new Vector2(.5f, .5f));
            promptIcon = Picture(promptPanel, "Иконка действия", art.Grab, 13, 8, 32, 32);
            var f = Panel(promptPanel, "Клавиша F", 52, 11, 32, 26, Surface);
            TextAt(f, "F", 0, 0, 32, 26, 16, Amber, true, TextAnchor.MiddleCenter);
            desktopPrompt = TextAt(promptPanel, "", 96, 0, 367, 49, 17, White, true);

            notePanel = Panel(hud.transform, "Уведомление", -351, -184, 702, 79, Ink, new Vector2(.5f, 0f));
            Rect(notePanel, "Акцент", 0, 18, 3, 42, Mint);
            desktopNote = TextAt(notePanel, "", 17, 7, 669, 65, 18, White);

            equipmentPanel = Panel(hud.transform, "Удерживаемое средство", 26, -96, 294, 69, Ink, new Vector2(0f, 0f));
            Picture(equipmentPanel, "Значок огнетушителя", art.Extinguisher, 10, 14, 42, 42);
            desktopEquipment = TextAt(equipmentPanel, "", 62, 7, 216, 26, 18, White, true);
            desktopAction = TextAt(equipmentPanel, "", 62, 33, 216, 28, 15, Muted);
        }

        private void BuildWristHUD()
        {
            var hud = MakeCanvas("HUD · запястье", rig.LeftHand.transform, 1);
            wristHUD = hud.gameObject;
            hud.renderMode = RenderMode.WorldSpace;
            hud.GetComponent<CanvasScaler>().enabled = false;
            var rect = (RectTransform)hud.transform;
            rect.sizeDelta = new Vector2(424, 198);
            rect.localScale = Vector3.one * .00065f;
            rect.localPosition = new Vector3(0f, .085f, -.075f);
            rect.localRotation = Quaternion.Euler(62f, 0f, 0f);
            var card = Panel(rect, "Цель и время", 0, 0, 424, 198, Ink);
            Rect(card, "Акцент", 0, 19, 3, 35, Amber);
            Picture(card, "Иконка таймера", art.Clock, 16, 14, 29, 29);
            wristClock = TextAt(card, "", 53, 9, 350, 40, 24, Amber, true);
            wristGoal = TextAt(card, "", 18, 52, 385, 66, 25, White, true);
            wristDetail = TextAt(card, "", 18, 122, 385, 63, 21, Mint);
        }

        private void UpdateHUD()
        {
            bool visible = !HasPanel && mission.InMission;
            desktopHUD.SetActive(!xr && visible);
            wristHUD.SetActive(xr && visible);
            if (!visible) return;

            int elapsed = Mathf.FloorToInt(mission.Elapsed);
            string clock = ClockText(elapsed);
            var detected = ContextTarget(rig.RightHand, out var icon);
            var tool = HeldItem();
            var held = tool?.Card;
            if (xr)
            {
                wristClock.text = clock + "     /     A · РАЦИЯ";
                wristGoal.text = mission.Goal;
                wristDetail.text = mission.CommandPending ? "Входящая команда по рации"
                    : detected ?? (held != null ? held.Agent + " · Trigger" : "");
                return;
            }

            desktopTaskType.text = mission.IsAssessment ? "ПРОВЕРКА" : "ТЕКУЩАЯ ЦЕЛЬ   /   " + mission.Scenario.Title.ToUpperInvariant();
            desktopClock.text = clock;
            desktopClock.color = mission.Withdrawing ? Amber : White;
            desktopGoal.text = mission.Goal;
            fireStatus.text = mission.FireOut ? "Потушен" : mission.FireProgress > 0f
                ? "Тушение " + Mathf.RoundToInt(100f * mission.FireProgress) + "%" : mission.FireKnown ? "Очаг осмотрен" : "Очаг не осмотрен";
            fireStatus.color = mission.FireOut ? Mint : Muted;
            personStatus.text = !mission.Scenario.rescue ? (mission.Withdrawing ? "Выход звена" : "Разведка") : mission.VictimSaved ? "В безопасности" : mission.VictimFound ? "Найден" : "Идёт поиск";
            personStatus.color = mission.VictimSaved ? Mint : Muted;
            fireGauge.sizeDelta = new Vector2(422f * mission.FireProgress, 3f);

            bool showPrompt = detected != null && !(rig.RightHand.HeldItem is FireExtinguisher extinguisher && extinguisher.IsSpraying);
            promptPanel.gameObject.SetActive(showPrompt);
            if (showPrompt)
            {
                desktopPrompt.text = detected;
                promptIcon.texture = icon;
                promptIcon.enabled = icon != null;
            }
            bool newNote = Time.time < mission.NotificationUntil && !string.IsNullOrEmpty(mission.Notification);
            notePanel.gameObject.SetActive(newNote || (mission.CommandPending && !mission.IsAssessment));
            desktopNote.text = newNote ? mission.Notification : mission.CommandPending ? "Открой рацию клавишей R и подтверди команду." : "";
            equipmentPanel.gameObject.SetActive(held != null);
            if (held != null)
            {
                desktopEquipment.text = held.Agent + "  ·  " + held.Model;
                desktopAction.text = tool.Prepared ? "Ресурс  " + Mathf.CeilToInt(tool.ChargeFraction * 100f) + "%  ·  ЛКМ подача" : "Tab  ·  проверить и подготовить";
            }
        }

        private string ContextTarget(Player.HandController hand, out Texture2D icon)
        {
            icon = null;
            if (!hand.gameObject.activeInHierarchy || !Physics.Raycast(hand.AimRay, out RaycastHit hit, 2.8f,
                WorldLayers.AimMask, QueryTriggerInteraction.Collide)) return null;
            var extinguisher = hit.collider.GetComponentInParent<FireExtinguisher>();
            if (extinguisher != null)
            {
                icon = art.Grab;
                return hand.IsHoldingItem ? "Маркировка · " + extinguisher.Card.Agent : "Взять · " + extinguisher.Card.Agent;
            }
            var target = hit.collider.GetComponentInParent<WorldTarget>();
            if (target == null) return null;
            icon = target.GetComponent<Fire.FireSource>() != null ? art.Fire
                : target.GetComponent<Victim.VictimNPC>() != null ? art.Person : art.Move;
            return target.Prompt;
        }

        private static string ClockText(int seconds) => $"{seconds / 60:00}:{seconds % 60:00}";
    }
}
