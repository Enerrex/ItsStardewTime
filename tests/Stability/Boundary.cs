// Headless boundary doubles only. All voting, accounting, aggregation, config copying,
// time scaling and synchronization decisions are compiled from production source.
using ItsStardewTime.Framework;
using ItsStardewTime.Framework.Config;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;

namespace Microsoft.Xna.Framework
{
    public readonly record struct Vector2(float X, float Y);
}
namespace Microsoft.Xna.Framework.Input
{
    public enum Keys { LeftControl, LeftShift, LeftAlt }
    public readonly struct KeyboardState
    {
        public bool IsKeyDown(Keys key) => Keyboard.Down.Contains(key);
    }
    public static class Keyboard
    {
        public static readonly HashSet<Keys> Down = new();
        public static KeyboardState GetState() => new();
    }
}

namespace StardewValley
{
    public class Buff
    {
        public int millisecondsDuration;
        public string source = "";
    }

    public enum Season { Spring }
    public class GameLocation
    {
        public int ExtraMillisecondsPerInGameMinute;
        public bool Freeze;
        public int Interval = 7000;
        public string Name = "TestLocation";
        public readonly List<NPC> characters = new();
    }
    public class Farmer
    {
        public long UniqueMultiplayerID;
        public string Name = "Player";
        public GameLocation currentLocation = new();
        public int health = 100;
        public int temporaryInvincibilityTimer;
        public int currentTemporaryInvincibilityDuration;
        public bool temporarilyInvincible;
    }
    public class NPC
    {
        public int movementPause;
    }
    public class FarmAnimal
    {
        public int pauseTimer;
    }
    public class Farm : GameLocation
    {
        public readonly List<FarmAnimal> Animals = new();
        public IEnumerable<FarmAnimal> getAllFarmAnimals() => Animals;
    }
    public class AnimalHouse : GameLocation
    {
        public readonly Dictionary<long, FarmAnimal> animals = new();
    }
    public class NetWorldState
    {
        public bool IsTimePaused;
    }
    public class NetRoot<T> where T : new()
    {
        public T Value = new();
    }
    public class KeyboardDispatcher
    {
        public object? Subscriber;
    }
    public class BuffDisplay
    {
        public readonly List<Buff> Buffs = new();
        public IEnumerable<Buff> GetSortedBuffs() => Buffs;
    }
    public static class Utility
    {
        public static int getSeasonNumber(string season) => 0;
        public static bool isFestivalDay(int day, Season season) => false;
    }
    public static class Game1
    {
        public static int ticks;
        public static int timeOfDay = 600;
        public static int realMilliSecondsPerGameTenMinutes = 7000;
        public static int gameTimeInterval;
        public static Farmer MasterPlayer = new() { UniqueMultiplayerID = 1 };
        public static Dictionary<long, Farmer> Players = new();
        public static GameClock currentGameTime = new();
        public static Farmer player = MasterPlayer;
        public static GameLocation currentLocation => player.currentLocation;
        public static string currentSeason = "spring";
        public static int dayOfMonth = 1;
        public static bool eventUp;
        public static bool IsMultiplayer => Context.IsMultiplayer;
        public static bool LocalTimePasses = true;
        public static object? activeClickableMenu;
        public static object? currentMinigame;
        public static NetRoot<NetWorldState> netWorldState = new();
        public static KeyboardDispatcher keyboardDispatcher = new();
        public static BuffDisplay buffsDisplay = new();
        public static readonly List<GameLocation> locations = new();
        public static bool shouldTimePass(bool ignoreMultiplayer) => LocalTimePasses;
        public static IEnumerable<Farmer> getOnlineFarmers() => Players.Values;
        public static Farmer getFarmer(long id) => GetPlayer(id) ?? MasterPlayer;
        public static Farmer? GetPlayer(long id) => Players.GetValueOrDefault(id);
    }
    public class GameClock
    {
        public TimeSpan ElapsedGameTime = TimeSpan.FromMilliseconds(16);
    }
}
namespace StardewValley.Menus
{
    public class BobberBar { }
}
namespace StardewValley.Monsters
{
    public class Monster : StardewValley.NPC
    {
        public int invincibleCountdown;
        public Microsoft.Xna.Framework.Vector2 Position;
    }
}
namespace StardewModdingAPI.Events
{
    public class UpdateTickedEventArgs : EventArgs
    {
        public bool IsMultipleOf(uint interval) => StardewValley.Game1.ticks % interval == 0;
    }
    public class UpdateTickingEventArgs : UpdateTickedEventArgs { }
    public class ButtonsChangedEventArgs : EventArgs { }
    public class ButtonPressedEventArgs : EventArgs { }
    public class WarpedEventArgs : EventArgs
    {
        public bool IsLocalPlayer = true;
        public StardewValley.GameLocation NewLocation = new();
    }
    public class PeerConnectedEventArgs : EventArgs
    {
        public IMultiplayerPeer Peer = new TestPeer();
    }
    public class PeerDisconnectedEventArgs : PeerConnectedEventArgs { }
    public class ModMessageReceivedEventArgs : EventArgs
    {
        public string FromModID = "test";
        public long FromPlayerID;
        public string Type = "";
        public object Payload = null!;
        public T ReadAs<T>() => (T)Payload;
    }
}
namespace StardewModdingAPI
{
    public enum SButton
    {
        None,
        Pause,
        F,
        Plus,
        Minus,
        LeftControl,
        P,
        W,
    }
    public enum LogLevel
    {
        Trace,
        Debug,
        Info,
        Warn,
        Error,
        Alert
    }
    public interface IMonitor
    {
        void Log(string message, LogLevel level = LogLevel.Debug);
        void LogOnce(string message, LogLevel level);
    }
    public interface IManifest
    {
        string UniqueID { get; }
        string Name { get; }
        string Version { get; }
    }
    public interface IMultiplayerPeerMod { string Version { get; } }
    public interface IMultiplayerPeer
    {
        long PlayerID { get; }
        IMultiplayerPeerMod? GetMod(string id);
    }
    public class TestPeer : IMultiplayerPeer, IMultiplayerPeerMod
    {
        public long PlayerID { get; set; } = 2;
        public string Version => "1.0.3";
        public IMultiplayerPeerMod? GetMod(string id) => this;
    }
    public interface IMultiplayerHelper
    {
        void SendMessage<T>(
            T message,
            string type,
            string[] modIDs,
            long[]? playerIDs = null
        );
    }
    public interface IGameLoopEvents
    {
        event EventHandler<Events.UpdateTickedEventArgs>? UpdateTicked;
        event EventHandler<Events.UpdateTickingEventArgs>? UpdateTicking;
        event EventHandler<EventArgs>? TimeChanged;
        event EventHandler<EventArgs>? DayStarted;
        event EventHandler<EventArgs>? ReturnedToTitle;
        event EventHandler<EventArgs>? SaveLoaded;
        event EventHandler<EventArgs>? Saving;
    }
    public interface IInputEvents
    {
        event EventHandler<Events.ButtonsChangedEventArgs>? ButtonsChanged;
        event EventHandler<Events.ButtonPressedEventArgs>? ButtonPressed;
    }
    public interface IPlayerEvents
    {
        event EventHandler<Events.WarpedEventArgs>? Warped;
    }
    public interface IMultiplayerEvents
    {
        event EventHandler<Events.PeerConnectedEventArgs>? PeerConnected;
        event EventHandler<Events.PeerDisconnectedEventArgs>? PeerDisconnected;
        event EventHandler<Events.ModMessageReceivedEventArgs>? ModMessageReceived;
    }
    public interface IModEvents
    {
        IGameLoopEvents GameLoop { get; }
        IInputEvents Input { get; }
        IPlayerEvents Player { get; }
        IMultiplayerEvents Multiplayer { get; }
    }
    public interface IModHelper
    {
        IMultiplayerHelper Multiplayer { get; }
        IModEvents Events { get; }
    }
    public static class Context
    {
        public static bool IsMultiplayer = true;
        public static bool IsMainPlayer = true;
        public static bool IsWorldReady = true;
        public static bool IsPlayerFree = true;
        public static int ScreenId;
    }
}
namespace StardewModdingAPI.Utilities
{
    public class KeybindList
    {
        public static readonly HashSet<SButton> Pressed = new();
        public static readonly HashSet<SButton> Held = new();
        private readonly SButton[] _buttons;

        public KeybindList(params SButton[] buttons) => _buttons = buttons;

        public bool JustPressed() =>
            !_buttons.Contains(SButton.None) &&
            _buttons.All(button => Pressed.Contains(button) || Held.Contains(button)) &&
            _buttons.Any(button => Pressed.Contains(button));
    }
    public class PerScreen<T>
    {
        private readonly Func<T> _create;
        private readonly Dictionary<int, T> _values = new();

        public PerScreen(Func<T> create) => _create = create;

        public T Value
        {
            get
            {
                if (!_values.TryGetValue(Context.ScreenId, out T? value))
                {
                    value = _create();
                    _values[Context.ScreenId] = value;
                }
                return value;
            }
        }

        public void ResetAllScreens() => _values.Clear();
    }
}
namespace ItsStardewTime.Framework.Config
{
    internal class ModSecondsPerMinuteConfig
    {
        public double GetSecondsPerMinute(StardewValley.GameLocation location) => location.Interval / 10000d;
    }
    internal class ModFreezeTimeConfig
    {
        public int? AnywhereAtTime = null;
        public bool ShouldFreeze(StardewValley.GameLocation location) => location.Freeze;
    }
}
namespace ItsStardewTime
{
    internal static class TimeMaster
    {
        internal static TimeSpeed TimeSpeed = null!;
        internal static void ResetTimeSpeeds() => TimeSpeed.Reset();
    }
    internal static class I18n
    {
        internal static string Message_PlayerJoinedAPausedGame(string name) => name;
        internal static string Message_PlayerVotedToPause(
            string name,
            int yes,
            double total
        ) => $"{yes}/{total}";
        internal static string Message_PlayerVotedToUnpause(
            string name,
            int yes,
            double total
        ) => $"{yes}/{total}";
        internal static string Message_OnTimeChange_TimeStopped() => "stopped";
        internal static string Message_OnLocationChange_TimeStoppedGlobally() => "global";
        internal static string Message_OnLocationChange_TimeStoppedHere() => "here";
        internal static string Message_OnLocationChange_TimeSpeedHere(int seconds) => "speed";
        internal static string Message_TimeStopped() => "stopped";
        internal static string Message_TimeResumed() => "resumed";
        internal static string Message_PlayerDoesNotHaveMod(string name, string mod) => name;
        internal static string Message_PlayerDoesNotHaveCorrectVersion(string name, string version) => name;
        internal static string Message_PlayerVersionComparison(
            string expected,
            string name,
            string actual
        ) => name;
    }
}
namespace ItsStardewTime.Framework
{
    internal static class Notifier
    {
        internal static void NotifyInChatBox(string message) { }
        internal static void ShortNotify(string message) { }
        internal static void QuickNotify(string message) { }
        internal static void NotifyErrorInChatBox(string message) { }
    }
}
internal sealed class Boundary :
    IMonitor,
    IManifest,
    IModHelper,
    IMultiplayerHelper,
    IModEvents,
    IGameLoopEvents,
    IInputEvents,
    IPlayerEvents,
    IMultiplayerEvents
{
    public string UniqueID => "test";
    public string Name => "ItsStardewTime";
    public string Version => "1.0.3";
    public IMultiplayerHelper Multiplayer => this;
    public IModEvents Events => this;
    public IGameLoopEvents GameLoop => this;
    public IInputEvents Input => this;
    public IPlayerEvents Player => this;
    IMultiplayerEvents IModEvents.Multiplayer => this;
    public event EventHandler<StardewModdingAPI.Events.UpdateTickedEventArgs>? UpdateTicked;
    public event EventHandler<UpdateTickingEventArgs>? UpdateTicking;
    public event EventHandler<EventArgs>? TimeChanged;
    public event EventHandler<EventArgs>? DayStarted;
    public event EventHandler<EventArgs>? ReturnedToTitle;
    public event EventHandler<EventArgs>? SaveLoaded;
    public event EventHandler<EventArgs>? Saving;
    public event EventHandler<ButtonsChangedEventArgs>? ButtonsChanged;
    public event EventHandler<ButtonPressedEventArgs>? ButtonPressed;
    public event EventHandler<WarpedEventArgs>? Warped;
    public event EventHandler<PeerConnectedEventArgs>? PeerConnected;
    public event EventHandler<PeerDisconnectedEventArgs>? PeerDisconnected;
    public event EventHandler<ModMessageReceivedEventArgs>? ModMessageReceived;
    internal readonly List<(object? Message, string Type, long[]? Players)> Messages = new();
    public void SendMessage<T>(
        T message,
        string type,
        string[] modIDs,
        long[]? playerIDs = null
    ) => Messages.Add((message, type, playerIDs));
    public void Log(string message, LogLevel level = LogLevel.Debug) { }
    public void LogOnce(string message, LogLevel level) { }
    internal void Tick()
    {
        UpdateTicking?.Invoke(this, new());
        UpdateTicked?.Invoke(this, new());
        StardewValley.Game1.ticks++;
    }
    internal void Load() => SaveLoaded?.Invoke(this, EventArgs.Empty);
    internal void Join() => PeerConnected?.Invoke(this, new());
    internal void Disconnect() => PeerDisconnected?.Invoke(this, new());
    internal void StartDay() => DayStarted?.Invoke(this, EventArgs.Empty);
    internal void ReturnToTitle() => ReturnedToTitle?.Invoke(this, EventArgs.Empty);
    internal void Save() => Saving?.Invoke(this, EventArgs.Empty);
    internal void ChangeTime() => TimeChanged?.Invoke(this, EventArgs.Empty);
    internal void Warp(StardewValley.GameLocation location)
    {
        StardewValley.Game1.player.currentLocation = location;
        Warped?.Invoke(this, new() { NewLocation = location });
    }
    internal void Receive<T>(
        long playerId,
        string type,
        T payload
    ) => ModMessageReceived?.Invoke(this, new()
    {
        FromPlayerID = playerId,
        Type = type,
        Payload = payload!,
    });
    internal void Press(params SButton[] buttons)
    {
        KeybindList.Pressed.Clear();
        KeybindList.Pressed.UnionWith(buttons);
        // SMAPI raises the aggregate event once, then a ButtonPressed for each new button.
        ButtonsChanged?.Invoke(this, new());
        foreach (SButton _ in buttons)
        {
            ButtonPressed?.Invoke(this, new());
        }
        KeybindList.Pressed.Clear();
    }
}
