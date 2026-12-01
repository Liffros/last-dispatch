namespace FirefighterVR.Core
{
    public enum MissionPhase { Menu, Active, Returning, Completed, Failed }
    public enum MissionMode { Training, Assessment }
    public enum ScenarioKind { Furniture, Spill, Withdrawal, Electrical }
    public enum FireClass { Unknown, A, B, C, E }
    public enum PowerStatus { Unknown, Disconnected, Live }
    public enum RadioAction { ReportFire, IdentifyLiquid, CheckPower, ReportVictim, ReportEquipment, Acknowledge, FinalReport, Replacement, Continue, RepeatFacts }
    public enum VictimState { WaitingInRoom, Following, PausedTooFar, Rescued }
}

