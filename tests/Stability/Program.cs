using System.Reflection;
using ItsStardewTime;
using ItsStardewTime.Framework;
using ItsStardewTime.Framework.Config;
using ItsStardewTime.Framework.enums;
using StardewModdingAPI;
using StardewModdingAPI.Utilities;
using StardewValley;

int passed = 0;
Run("threshold boundaries and config Update", Thresholds);
Run("zero-percent voting, disabling and notification counts", Voting);
Run("Fair intervals, repeated messages, tick zero and daily reset", Accounting);
Run("Fair selection after completed pauses and daily reset", FairSelection);
Run("cutscene-only pausing across policies and players", CutsceneOnly);
Run("activity pause defaults, config reload and single-player behavior", ActivityPauseSettings);
Run("activity filtering preserves explicit and automatic freezes", ActivityPauseOverrides);
Run("Fair accounting excludes disabled activity intervals", ActivityPauseAccounting);
Run("host location settings and deferred polling", Locations);
Run("unchanged join and reconnect snapshots", Joining);
Run("departing peer preserves the active host", PeerDeparture);
Run("session cache and override reset", Sessions);
Run("manual unfreeze precedence and reset", Overrides);
Run("clock progress only within the same interval", ClockSync);
Run("timed buffs acquired during a freeze", BuffProtection);
Run("activity transitions send only the settled shared state", ActivityMessages);
Run("shortcuts execute once for simultaneous button presses", ShortcutInput);
Run("unchanged updates and location polling do not resend settings", StableTraffic);
Run("continuous freezes release obsolete monster snapshots", MonsterSnapshots);
Console.WriteLine($"Passed {passed} regression groups.");

void Run(string name, Action test)
{
    test();
    passed++;
    Console.WriteLine($"PASS {name}");
}

static void Equal<T>(T expected, T actual)
{
    if (!EqualityComparer<T>.Default.Equals(expected, actual))
    {
        throw new Exception($"Expected {expected}, got {actual}");
    }
}

static (PlayerStates States, ModConfig Config, Boundary Boundary) Setup()
{
    Context.IsMainPlayer = true;
    Context.IsMultiplayer = true;
    Context.IsWorldReady = true;
    Context.IsPlayerFree = true;
    Context.ScreenId = 0;
    Game1.ticks = 0;
    Game1.timeOfDay = 600;
    Game1.gameTimeInterval = 0;
    Game1.Players.Clear();
    Game1.MasterPlayer = new() { UniqueMultiplayerID = 1 };
    Game1.player = Game1.MasterPlayer;
    Game1.eventUp = false;
    Game1.LocalTimePasses = true;
    Game1.activeClickableMenu = null;
    Game1.currentMinigame = null;
    Game1.netWorldState = new();
    Game1.keyboardDispatcher = new();
    Game1.buffsDisplay = new();
    Game1.locations.Clear();
    KeybindList.Pressed.Clear();
    KeybindList.Held.Clear();
    Microsoft.Xna.Framework.Input.Keyboard.Down.Clear();
    Game1.Players.Add(1, Game1.MasterPlayer);
    Game1.Players.Add(2, new() { UniqueMultiplayerID = 2 });
    Boundary boundary = new();
    TimeMaster.TimeSpeed = new(boundary, boundary);
    ModConfig config = new() { RelativeTimeSpeed = false, AnyCutscenePauses = false };
    PlayerStates states = new(
        config,
        boundary,
        boundary,
        boundary
    );
    states.Add(1);
    return (states, config, boundary);
}

static bool Frozen(PlayerStates states)
{
    states.GetSharedTimeSpeedSettings(
        out _,
        out bool? manual,
        out AutoFreezeReason auto
    );
    return manual ?? auto != AutoFreezeReason.None;
}

static void Thresholds()
{
    ModConfig config = new();
    double[] thresholds =
    {
        0d,
        -1d,
        0.01,
        0.5,
        1,
        2,
        double.NaN,
        double.PositiveInfinity,
        double.NegativeInfinity,
    };
    foreach (double _threshold in thresholds)
    {
        config.VoteThresholdPercent = _threshold;
        Equal(double.PositiveInfinity, config.GetVoteThresholdCount(0));
        Equal(double.PositiveInfinity, config.GetVoteThresholdCount(-1));
        Equal(1d, config.GetVoteThresholdCount(1));
    }
    config.VoteThresholdPercent = 0;
    Equal(1d, config.GetVoteThresholdCount(4));
    config.VoteThresholdPercent = 0.51;
    Equal(3d, config.GetVoteThresholdCount(4));
    config.VoteThresholdPercent = 0.60f;
    Equal(3d, config.GetVoteThresholdCount(5));
    config.VoteThresholdPercent = 0.675f;
    Equal(27d, config.GetVoteThresholdCount(40));
    config.VoteThresholdPercent = Math.BitIncrement(0.6);
    Equal(4d, config.GetVoteThresholdCount(5));
    config.VoteThresholdPercent = double.NaN;
    Equal(4d, config.GetVoteThresholdCount(4));
    config.VoteThresholdPercent = -1;
    Equal(1d, config.GetVoteThresholdCount(4));
    config.VoteThresholdPercent = 2;
    Equal(4d, config.GetVoteThresholdCount(4));
    config.Update(new() { VoteThresholdPercent = 0.25, EnableVotePause = false });
    Equal(0.25, config.VoteThresholdPercent);
    Equal(false, config.EnableVotePause);
    config.Update(new()); // GMCM reset follows this path.
    Equal(1d, config.VoteThresholdPercent);
}

static void Voting()
{
    var (states, config, boundary) = Setup();
    config.PauseMode = PauseMode.Any;
    config.VoteThresholdPercent = 0;
    states.Add(2);
    Equal(false, Frozen(states));
    states.UpdateVote(1, true);
    Equal(true, Frozen(states));
    Equal("1/1", boundary.Messages.Last(m => m.Type == Messages.VoteUpdateMessage).Message);
    states.UpdateVote(1, false);
    Equal(false, Frozen(states));
    Equal("0/1", boundary.Messages.Last(m => m.Type == Messages.VoteUpdateMessage).Message);
    config.EnableVotePause = false;
    states.UpdateVote(1, true);
    Equal(false, Frozen(states));
    states.Clear();
    Game1.MasterPlayer = null!;
    Equal(false, Frozen(states));
}

static void Accounting()
{
    // Access the production private state without widening the mod's API.
    Type type = typeof(PlayerStates).GetNestedType("PlayerState", BindingFlags.NonPublic)!;
    object state = Activator.CreateInstance(type, true)!;
    void Pause(bool paused) => type.GetMethod("UpdatePauseState", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(state, new object[] { paused });
    void Reset() => type.GetMethod("DayStarted", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(state, null);
    int Total() => (int)type.GetProperty("TotalTicksPaused", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(state)!;
    void Location(AutoFreezeReason reason) => type.GetProperty("AutoFreezeReason", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(state, reason);
    Game1.ticks = 0;
    Pause(true);
    Game1.ticks = 10;
    Pause(true);
    Equal(10, Total());
    Game1.ticks = 20;
    Pause(false);
    Pause(false);
    Equal(20, Total());
    Game1.ticks = 30;
    Pause(true);
    Game1.ticks = 40;
    Pause(false);
    Equal(30, Total());
    Location(AutoFreezeReason.FrozenForLocation);
    Game1.ticks = 50;
    Pause(true);
    Location(AutoFreezeReason.None);
    Game1.ticks = 60;
    Equal(50, Total()); // Overlapping reasons form one continuous interval.
    Reset();
    Equal(0, Total());
    Game1.ticks = 70;
    Pause(false);
    Equal(10, Total());
    Reset();
    Equal(0, Total());
    Game1.ticks = 80;
    Location(AutoFreezeReason.FrozenForLocation);
    Game1.ticks = 90;
    Location(AutoFreezeReason.FrozenForLocation);
    Equal(10, Total());
    Game1.ticks = 100;
    Location(AutoFreezeReason.None);
    Equal(20, Total());
}

static void FairSelection()
{
    var (states, config, _) = Setup();
    config.EnableVotePause = false;
    states.Add(2);
    states.UpdatePauseState(1, true);
    Game1.ticks = 20;
    states.UpdatePauseState(1, false);
    states.UpdatePauseState(2, true);
    Equal(true, Frozen(states));
    Game1.ticks = 50;
    states.ForceRecompute();
    Equal(false, Frozen(states));
    states.DayStarted();
    Equal(true, Frozen(states));
}

static void CutsceneOnly()
{
    PauseMode[] modes =
    {
        PauseMode.Fair,
        PauseMode.Any,
        PauseMode.All,
        PauseMode.Host,
        PauseMode.Half,
        PauseMode.Majority,
    };
    foreach (PauseMode _mode in modes)
    {
        var (states, config, _) = Setup();
        config.EnableActivityPause = false;
        config.AnyCutscenePauses = true;
        config.RelativeTimeSpeed = true;
        config.PauseMode = _mode;
        states.Add(2);

        states.UpdatePauseState(1, true);
        Equal(false, Frozen(states));
        Equal(7000, TimeMaster.TimeSpeed.TickInterval);
        states.UpdatePauseState(2, true);
        Equal(false, Frozen(states));
        Equal(7000, TimeMaster.TimeSpeed.TickInterval);

        foreach (long _playerId in new long[] { 1, 2 })
        {
            states.UpdateEventActivity(_playerId, true);
            Equal(true, Frozen(states));
            states.UpdateEventActivity(_playerId, false);
            // Finishing or skipping an event resumes even if both activity reports are still true.
            Equal(false, Frozen(states));
            Equal(7000, TimeMaster.TimeSpeed.TickInterval);
        }

        states.UpdateEventActivity(1, true);
        states.UpdateEventActivity(2, true);
        states.UpdateEventActivity(1, false);
        Equal(true, Frozen(states));
        states.UpdateEventActivity(2, false);
        Equal(false, Frozen(states));

        config.AnyCutscenePauses = false;
        states.ForceRecompute();
        states.UpdateEventActivity(1, true);
        Equal(false, Frozen(states));
        Equal(7000, TimeMaster.TimeSpeed.TickInterval);
    }
}

static void ActivityPauseSettings()
{
    ModConfig defaults = new();
    Equal(true, defaults.EnableActivityPause);
    Equal(PauseMode.Fair, defaults.PauseMode);
    Equal(true, defaults.AnyCutscenePauses);
    Equal(true, defaults.RelativeTimeSpeed);

    var (states, config, _) = Setup();
    config.PauseMode = PauseMode.All;
    config.RelativeTimeSpeed = true;
    states.Add(2);
    states.UpdatePauseState(1, true);
    Equal(false, Frozen(states));
    Equal(14000, TimeMaster.TimeSpeed.TickInterval);
    states.UpdatePauseState(2, true);
    Equal(true, Frozen(states));

    // Reload while both reports remain active: clients do not need to reopen their menus.
    config.EnableActivityPause = false;
    states.ForceRecompute();
    states.UpdateAllClients();
    Equal(false, Frozen(states));
    Equal(7000, TimeMaster.TimeSpeed.TickInterval);
    config.EnableActivityPause = true;
    states.ForceRecompute();
    states.UpdateAllClients();
    Equal(true, Frozen(states));
    Equal(14000, TimeMaster.TimeSpeed.TickInterval);

    config.Update(new() { EnableActivityPause = false });
    states.ForceRecompute();
    states.UpdateAllClients();
    Equal(false, Frozen(states));
    Equal(7000, TimeMaster.TimeSpeed.TickInterval);
    config.Update(new()); // GMCM reset restores the enabled default.
    states.ForceRecompute();
    states.UpdateAllClients();
    Equal(true, config.EnableActivityPause);
    Equal(true, Frozen(states));

    var (soloStates, soloConfig, _) = Setup();
    soloConfig.EnableActivityPause = false;
    Context.IsMultiplayer = false;
    try
    {
        soloStates.UpdatePauseState(1, true);
        Equal(true, Frozen(soloStates));
        soloStates.UpdatePauseState(1, false);
        Equal(false, Frozen(soloStates));
    }
    finally
    {
        Context.IsMultiplayer = true;
    }
}

static void ActivityPauseOverrides()
{
    var (states, config, _) = Setup();
    config.EnableActivityPause = false;
    config.RelativeTimeSpeed = true;
    config.AnyCutscenePauses = true;
    config.PauseMode = PauseMode.All;
    states.Add(2);
    states.UpdatePauseState(1, true);
    states.UpdatePauseState(2, true);

    states.UpdateVote(1, true);
    Equal(false, Frozen(states));
    states.UpdateVote(2, true);
    Equal(true, Frozen(states));
    states.UpdateVote(2, false);
    Equal(false, Frozen(states));
    states.UpdateVote(1, false);

    states.SetFreezeOverride(true);
    Equal(true, Frozen(states));
    states.SetFreezeOverride(null);
    Equal(false, Frozen(states));

    states.UpdateTimeSpeedSettings(1, autoFreeze: AutoFreezeReason.FrozenForLocation);
    Equal(false, Frozen(states)); // All still requires both players to qualify.
    Equal(14000, TimeMaster.TimeSpeed.TickInterval); // Location requests still slow time.
    states.UpdateTimeSpeedSettings(2, autoFreeze: AutoFreezeReason.FrozenForLocation);
    Equal(true, Frozen(states));
    states.UpdateTimeSpeedSettings(1, autoFreeze: AutoFreezeReason.None);
    states.UpdateTimeSpeedSettings(2, autoFreeze: AutoFreezeReason.None);
    Equal(false, Frozen(states));
    Equal(7000, TimeMaster.TimeSpeed.TickInterval);

    states.UpdateTimeSpeedSettings(1, autoFreeze: AutoFreezeReason.FrozenAtTime);
    Equal(true, Frozen(states));
    states.UpdateEventActivity(2, true);
    states.SetFreezeOverride(false);
    Equal(false, Frozen(states)); // Explicit unfreeze still overrides both cutscenes and automatic freezes.
    states.SetFreezeOverride(null);
    Equal(true, Frozen(states));
    states.UpdateTimeSpeedSettings(1, autoFreeze: AutoFreezeReason.None);
    Equal(true, Frozen(states));
    states.UpdateEventActivity(2, false);
    Equal(false, Frozen(states));
}

static void ActivityPauseAccounting()
{
    var (states, config, _) = Setup();
    config.EnableActivityPause = false;
    states.Add(2);
    states.UpdatePauseState(1, true);
    Game1.ticks = 100;
    config.EnableActivityPause = true;
    states.ForceRecompute();
    states.UpdateAllClients();
    Game1.ticks = 110;
    states.UpdatePauseState(1, false);
    states.UpdatePauseState(2, true);
    Equal(true, Frozen(states));
    Game1.ticks = 125;
    states.ForceRecompute();
    Equal(false, Frozen(states)); // Player 1 has 10 qualifying ticks; player 2 has 15.

    config.EnableActivityPause = false;
    states.ForceRecompute();
    states.UpdateAllClients();
    Game1.ticks = 225;
    config.EnableActivityPause = true;
    states.ForceRecompute();
    states.UpdateAllClients();
    states.UpdatePauseState(2, false);
    states.UpdatePauseState(1, true);
    Game1.ticks = 231;
    states.ForceRecompute();
    Equal(false, Frozen(states)); // Disabled time did not increase player 2's total.

    var (locationStates, locationConfig, _) = Setup();
    locationConfig.EnableActivityPause = false;
    locationStates.Add(2);
    locationStates.UpdateTimeSpeedSettings(1, autoFreeze: AutoFreezeReason.FrozenForLocation);
    locationStates.UpdatePauseState(1, true);
    Game1.ticks = 20;
    locationStates.UpdateTimeSpeedSettings(1, autoFreeze: AutoFreezeReason.None);
    locationStates.UpdatePauseState(1, false);
    locationConfig.EnableActivityPause = true;
    locationStates.ForceRecompute();
    locationStates.UpdatePauseState(2, true);
    Game1.ticks = 30;
    locationStates.ForceRecompute();
    Equal(true, Frozen(locationStates)); // Location time still counts: 20 ticks versus 10.
    Game1.ticks = 50;
    locationStates.ForceRecompute();
    Equal(false, Frozen(locationStates));
}

static void Locations()
{
    var (states, config, _) = Setup();
    config.EnableVotePause = false;
    states.UpdateTimeSpeedSettings(
        1,
        tickInterval: 14000,
        autoFreeze: AutoFreezeReason.FrozenForLocation
    );
    Equal(14000, TimeMaster.TimeSpeed.TickInterval);
    Equal(true, Frozen(states));
    states.UpdateTimeSpeedSettings(
        1,
        tickInterval: 9000,
        autoFreeze: AutoFreezeReason.None,
        skipUpdate: true
    );
    states.PollForLocationUpdates(); // No remote player exists to mark modified.
    Equal(9000, TimeMaster.TimeSpeed.TickInterval);
    Equal(false, Frozen(states));
}

static void Joining()
{
    var (states, config, boundary) = Setup();
    config.PauseMode = PauseMode.Any;
    states.ForceRecompute();
    states.UpdateAllClients();
    boundary.Messages.Clear();
    states.Add(2);
    AssertSnapshot();
    states.Remove(2);
    boundary.Messages.Clear();
    states.Add(2);
    AssertSnapshot();

    void AssertSnapshot()
    {
        var snapshot = boundary.Messages.Single(m => m.Type == Messages.SetTimeSpeed && m.Players?.SequenceEqual(new long[] { 2 }) == true);
        var command = (SetTimeSpeedCommand)snapshot.Message!;
        Equal(TimeMaster.TimeSpeed.TickInterval, command.TickInterval);
        Equal(Frozen(states), command.IsTimeFrozen);
        Equal(Game1.timeOfDay, command.TimeOfDay);
    }
}

static void PeerDeparture()
{
    var (states, config, _) = Setup();
    config.PauseMode = PauseMode.Any;
    states.Add(2);
    states.UpdatePauseState(2, true);
    states.SetFreezeOverride(true);
    states.Remove(2);
    Equal(true, Frozen(states));
    states.SetFreezeOverride(null);
    Equal(false, Frozen(states));
    states.UpdateTimeSpeedSettings(1, tickInterval: 9200);
    Equal(9200, TimeMaster.TimeSpeed.TickInterval);
}

static void Sessions()
{
    var (states, _, _) = Setup();
    states.SetFreezeOverride(true);
    Equal(true, Frozen(states));
    states.Clear();
    states.Add(1);
    Equal(false, Frozen(states));
    Equal(false, TimeMaster.TimeSpeed.IsTimeFrozen);
}

static void Overrides()
{
    var (_, _, _) = Setup();
    foreach (AutoFreezeReason _reason in Enum.GetValues<AutoFreezeReason>())
    {
        foreach (bool? _manual in new bool?[] { null, false, true })
        {
            TimeMaster.TimeSpeed.UpdateTimeSpeed(
                autoFreeze: _reason,
                manualOverride: _manual,
                clearPreviousOverrides: true
            );
            SetTimeSpeedCommand command = new(
                7000,
                _manual,
                _reason
            );
            Equal(command.IsTimeFrozen, TimeMaster.TimeSpeed.IsTimeFrozen);
        }
    }
    TimeMaster.TimeSpeed.TimeHelper.SetTime(0.8);
    TimeMaster.TimeSpeed.Reset();
    Equal(false, TimeMaster.TimeSpeed.IsTimeFrozen);
    Equal(0d, TimeMaster.TimeSpeed.TimeHelper.TickProgress);
    Equal(7000, TimeMaster.TimeSpeed.TickInterval);
}

static void ClockSync()
{
    Setup();
    Game1.timeOfDay = 2350;
    TimeHelper sender = TimeMaster.TimeSpeed.TimeHelper;
    sender.SetTime(0.94);
    SetTimeSpeedCommand Snapshot() => new(
        7000,
        null,
        AutoFreezeReason.None
    );
    SetTimeSpeedCommand prior = Snapshot();
    Equal(0.94, prior.TickProgress);
    Game1.timeOfDay = 2400;
    SetTimeSpeedCommand boundary = Snapshot();
    Equal(2400, boundary.TimeOfDay);
    Equal(0d, boundary.TickProgress);
    sender.SetTime(0.75);
    SetTimeSpeedCommand current = Snapshot();

    StardewModdingAPI.Context.IsMainPlayer = false;
    try
    {
        Game1.timeOfDay = 2350;
        TimeHelper receiver = new(useGameTimeInterval: true);
        receiver.SetTime(0.90);
        current.ApplyProgress(receiver);
        Equal(0.90, receiver.TickProgress);
        Game1.timeOfDay = 2400;
        prior.ApplyProgress(receiver);
        Equal(0d, receiver.CurrentIntervalProgress);
        current.ApplyProgress(receiver);
        Equal(0.75, receiver.TickProgress);
        receiver.Update();
        Equal(true, receiver.TickProgress >= 0.75 && receiver.TickProgress < 0.76);
        double afterUpdate = receiver.TickProgress;
        current.ApplyProgress(receiver);
        Equal(afterUpdate, receiver.TickProgress);
    }
    finally
    {
        StardewModdingAPI.Context.IsMainPlayer = true;
    }
}

static void BuffProtection()
{
    BuffDurationLocks locks = new();
    Buff first = new() { millisecondsDuration = 900 };
    Buff acquired = new() { millisecondsDuration = 500 };
    locks.Protect(first);
    first.millisecondsDuration -= 16;
    locks.Protect(first);
    locks.Protect(acquired);
    acquired.millisecondsDuration -= 16;
    locks.Protect(acquired);
    Equal(900, first.millisecondsDuration);
    Equal(500, acquired.millisecondsDuration);
    acquired.millisecondsDuration = -2;
    locks.Protect(acquired);
    Equal(-2, acquired.millisecondsDuration);
    locks.Clear();
    first.millisecondsDuration = 200;
    locks.Protect(first);
    Equal(200, first.millisecondsDuration);
}

static (TimeController Controller, ModConfig Config, Boundary Boundary) SetupController()
{
    var (_, config, boundary) = Setup();
    config.PauseMode = PauseMode.Any;
    config.RelativeTimeSpeed = true;
    config.AnyCutscenePauses = true;
    TimeController controller = new(
        boundary,
        boundary,
        boundary,
        config
    );
    boundary.Load();
    boundary.Join();
    boundary.Messages.Clear();
    return (controller, config, boundary);
}

static void ActivityMessages()
{
    var (_, _, boundary) = SetupController();
    // A cutscene changes both reports in one received batch. Don't publish the
    // intermediate freeze at the old speed before relative slowdown is known.
    boundary.Receive(
        2,
        Messages.UpdateEventState,
        true
    );
    boundary.Receive(
        2,
        Messages.UpdatePauseRequestState,
        true
    );
    Equal(0, boundary.Messages.Count);
    boundary.Tick();
    Equal(1, boundary.Messages.Count);
    var paused = (SetTimeSpeedCommand)boundary.Messages.Single().Message!;
    Equal(true, paused.IsTimeFrozen);
    Equal(14000, paused.TickInterval);

    boundary.Messages.Clear();
    boundary.Receive(
        2,
        Messages.UpdateEventState,
        false
    );
    boundary.Receive(
        2,
        Messages.UpdatePauseRequestState,
        false
    );
    Equal(0, boundary.Messages.Count);
    boundary.Tick();
    Equal(1, boundary.Messages.Count);
    Equal(false, TimeMaster.TimeSpeed.IsTimeFrozen);
    Equal(7000, TimeMaster.TimeSpeed.TickInterval);

    // State changes entirely within a batch shouldn't cause a freeze/unfreeze
    // broadcast cycle, even when there are many reports to process.
    boundary.Messages.Clear();
    for (int _change = 0; _change < 100; _change++)
    {
        boundary.Receive(
            2,
            Messages.UpdatePauseRequestState,
            true
        );
        boundary.Receive(
            2,
            Messages.UpdatePauseRequestState,
            false
        );
    }
    boundary.Tick();
    Equal(0, boundary.Messages.Count);

    // Host-local event/activity detection must also publish one combined result.
    Game1.eventUp = true;
    Game1.LocalTimePasses = false;
    boundary.Tick();
    Equal(1, boundary.Messages.Count);
    Equal(true, TimeMaster.TimeSpeed.IsTimeFrozen);
    Equal(14000, TimeMaster.TimeSpeed.TickInterval);
    boundary.Messages.Clear();
    Game1.eventUp = false;
    Game1.LocalTimePasses = true;
    boundary.Tick();
    Equal(1, boundary.Messages.Count);
    Equal(false, TimeMaster.TimeSpeed.IsTimeFrozen);
    Equal(7000, TimeMaster.TimeSpeed.TickInterval);
}

static void ShortcutInput()
{
    var (_, config, boundary) = SetupController();
    config.Keys.FreezeTime = new(SButton.F);
    boundary.Press(SButton.F, SButton.W);
    Equal(true, TimeMaster.TimeSpeed.IsTimeFrozen);
    Equal(1, boundary.Messages.Count(message => message.Type == Messages.VoteUpdateMessage));
    Equal(1, boundary.Messages.Count(message => message.Type == Messages.SetTimeSpeed));
    boundary.Messages.Clear();
    boundary.Press(SButton.F, SButton.W);
    Equal(false, TimeMaster.TimeSpeed.IsTimeFrozen);
    Equal(1, boundary.Messages.Count(message => message.Type == Messages.VoteUpdateMessage));

    config.Keys.IncreaseTickInterval = new(SButton.Plus);
    Microsoft.Xna.Framework.Input.Keyboard.Down.Add(Microsoft.Xna.Framework.Input.Keys.LeftControl);
    boundary.Press(SButton.LeftControl, SButton.Plus);
    // Host 107000 ms and farmhand 7000 ms are averaged once.
    Equal(57000, TimeMaster.TimeSpeed.TickInterval);
    Microsoft.Xna.Framework.Input.Keyboard.Down.Clear();

    config.Keys.VoteForPause = new(SButton.LeftControl, SButton.P);
    Context.IsMainPlayer = false;
    Game1.player = Game1.Players[2];
    boundary.Messages.Clear();
    boundary.Press(
        SButton.LeftControl,
        SButton.P,
        SButton.W
    );
    Equal(1, boundary.Messages.Count);
    Equal(Messages.UpdateVoteForPause, boundary.Messages.Single().Type);
    Equal(true, (bool)boundary.Messages.Single().Message!);
    boundary.Messages.Clear();
    KeybindList.Held.Add(SButton.LeftControl);
    boundary.Press(SButton.P, SButton.W);
    Equal(1, boundary.Messages.Count);
    Equal(false, (bool)boundary.Messages.Single().Message!);

    boundary.Messages.Clear();
    Game1.keyboardDispatcher.Subscriber = new object();
    boundary.Press(SButton.P);
    Equal(0, boundary.Messages.Count);
    Game1.keyboardDispatcher.Subscriber = null;
    Context.IsWorldReady = false;
    boundary.Press(SButton.P);
    Equal(0, boundary.Messages.Count);
}

static void StableTraffic()
{
    var (_, config, boundary) = SetupController();
    config.PauseMode = PauseMode.Fair;
    for (int _tick = 0; _tick < 600; _tick++)
    {
        boundary.Tick();
    }
    Equal(0, boundary.Messages.Count);

    // Moving between different maps with equal settings also needs no packets.
    for (int _warp = 0; _warp < 30; _warp++)
    {
        boundary.Warp(new());
        Game1.Players[2].currentLocation = new();
        for (int _tick = 0; _tick < 62; _tick++)
        {
            boundary.Tick();
        }
    }
    Equal(0, boundary.Messages.Count);
    Equal(false, TimeMaster.TimeSpeed.IsTimeFrozen);

    // Farmhands report each real transition once; an unchanged open fishing
    // menu must not keep sending pause requests on subsequent ticks.
    Context.IsMainPlayer = false;
    Game1.player = Game1.Players[2];
    Game1.activeClickableMenu = new StardewValley.Menus.BobberBar();
    for (int _tick = 0; _tick < 120; _tick++)
    {
        boundary.Tick();
    }
    Equal(1, boundary.Messages.Count);
    Equal(true, (bool)boundary.Messages.Single().Message!);
    boundary.Messages.Clear();
    Game1.activeClickableMenu = null;
    for (int _tick = 0; _tick < 120; _tick++)
    {
        boundary.Tick();
    }
    Equal(1, boundary.Messages.Count);
    Equal(false, (bool)boundary.Messages.Single().Message!);
}

static void MonsterSnapshots()
{
    var (controller, config, boundary) = SetupController();
    config.Keys.FreezeTime = new(SButton.F);
    boundary.Press(SButton.F);
    var locks = (Dictionary<StardewValley.Monsters.Monster, Microsoft.Xna.Framework.Vector2>)
        typeof(TimeController).GetField("_monsterLocks", BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(controller)!;

    StardewValley.Monsters.Monster remoteMonster = new();
    Game1.Players[2].currentLocation.characters.Add(remoteMonster);
    for (int _floor = 0; _floor < 30; _floor++)
    {
        GameLocation floor = new();
        floor.characters.Add(new StardewValley.Monsters.Monster());
        boundary.Warp(floor);
        for (int _tick = 0; _tick < 7; _tick++)
        {
            boundary.Tick();
        }
        // Only the current host floor and the farmhand's map still need locks.
        Equal(2, locks.Count);
        Equal(true, locks.ContainsKey(remoteMonster));
        Equal(true, TimeMaster.TimeSpeed.IsTimeFrozen);
    }

    // A removed monster must not survive through its protection snapshot.
    Game1.Players[2].currentLocation.characters.Clear();
    for (int _tick = 0; _tick < 7; _tick++)
    {
        boundary.Tick();
    }
    Equal(1, locks.Count);

    // Turning protection off and back on during a freeze starts fresh, rather
    // than restoring an old position after a monster was allowed to move.
    config.LockMonsters = false;
    controller.ReloadConfig();
    for (int _tick = 0; _tick < 7; _tick++)
    {
        boundary.Tick();
    }
    Equal(0, locks.Count);
    var monster = (StardewValley.Monsters.Monster)Game1.currentLocation.characters.Single();
    monster.Position = new(40, 80);
    config.LockMonsters = true;
    controller.ReloadConfig();
    for (int _tick = 0; _tick < 7; _tick++)
    {
        boundary.Tick();
    }
    Equal(new Microsoft.Xna.Framework.Vector2(40, 80), monster.Position);
    Equal(1, locks.Count);
    boundary.Press(SButton.F);
    boundary.Tick();
    Equal(0, locks.Count);
}
