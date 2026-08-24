// -----------------------------------------------------------------------------
//  A small but complete Terminal.Gui v2 app: menu bar + status bar + interactive
//  content.  Run it:  dotnet run   (F9/menu or the status bar quits)
//
//  🤖 AI assistants / agents: READ ./AGENTS.md FIRST.
//     Terminal.Gui v2 is a COMPLETE REWRITE. Pre-2025 training data and most web
//     examples are v1 and will not compile. The canonical v2 patterns are in AGENTS.md.
// -----------------------------------------------------------------------------

using ASCOM.Alpaca.Discovery;
using ASCOM.Common;
using Terminal.Gui.App;           // Application, IApplication, MessageBox
using Terminal.Gui.Configuration; // ConfigurationManager
using Terminal.Gui.Input;         // Key, Command
using Terminal.Gui.ViewBase;      // View, Pos, Dim
using Terminal.Gui.Views;         // Runnable, Label, Button, MenuBar, StatusBar, Shortcut
using ThreeBodyImagingTerminal.AlpacaDriver.Telescope;

ConfigurationManager.Enable (ConfigLocations.All);
ThemeManager.Theme = "Amber Phosphor";

// Instance lifecycle — NOT static Init/Run/Shutdown:  Create() -> Run<T>() -> Dispose().
Application
    .Create ()
    .Run<MainWindow> ()
    .Dispose ();

// `Runnable` is a full-screen, borderless root (use `Window` if you want a bordered box).
// A typical app puts a MenuBar at the top, a StatusBar at the bottom, and content between.
//
// `public` so the optional test project can construct it (scaffold it with `--WithTests`).
// Terminal.Gui views can be built and exercised headlessly — no terminal needed for logic tests.
public sealed class MainWindow : Runnable
{
    public MainWindow ()
    {
        Title = "Three Body Imaging Terminal";

        // --- Menu bar -------------------------------------------------------
        // Menus is a collection of MenuBarItem; each holds MenuItems with an Action.
        MenuBar menu = new ()
        {
            Menus =
            [
                new MenuBarItem ("_File", [new MenuItem ("_Quit", "", () => App?.RequestStop ())]),
                new MenuBarItem ("_Help", [new MenuItem ("_About", "", ShowAbout)])
            ]
        };

        // --- Status bar (key hints) ----------------------------------------
        StatusBar status = new ();
        status.Add (new Shortcut (Key.F1, "About", ShowAbout));
        status.Add (new Shortcut (Application.GetDefaultKey (Command.Quit), "Quit", () => App?.RequestStop ()));

        // --- Content (laid out between the menu and status bars) -----------
        // Layout is DECLARATIVE — Pos/Dim, never hardcoded coordinates.
        View content = new ()
        {
            Y = Pos.Bottom (menu),
            Width = Dim.Fill (),
            Height = Dim.Fill (status)   // fill down to (but not over) the status bar
        };

        ThreeImagingTelescope telescope = new ();
        List<AscomDevice> discoveredDevices = [];
        List<View> telescopeButtons = [];
        List<View> cameraButtons = [];

        Label banner = new ()
        {
            Text = """                                                                                                              
			                                         _.oo.
			                 _.u[[/;:,.         .odMMMMMM'
			              .o888UU[[[/;:-.  .o@P^    MMM^
			             oN88888UU[[[/;::-.        dP^
			            dNMMNN888UU[[[/;:--.   .o@P^
			╺┳╸╻ ╻┏━┓┏━╸┏━╸┏┓ ┏━┓╺┳┓╻ ╻╻┏┳┓┏━┓┏━╸╻┏┓╻┏━╸                                       
			 ┃ ┣━┫┣┳┛┣╸ ┣╸ ┣┻┓┃ ┃ ┃┃┗┳┛┃┃┃┃┣━┫┃╺┓┃┃┗┫┃╺┓
			 ╹ ╹ ╹╹┗╸┗━╸┗━╸┗━┛┗━┛╺┻┛ ╹ ╹╹ ╹╹ ╹┗━┛╹╹ ╹┗━┛             				
			       .@^  YUU[[[/o@^;::---..           "The terminal"
			     oMP     ^/o@P^;:::---..
			  .dMMM    .o@^ ^;::---...
			 dMMMMMMM@^`       `^^^^
			YMMMUP^
			 ^^
""",
            X = Pos.Center(),
            Y = 0
        };

        Label connectionStatus = new ()
        {
            Text = "Discover Alpaca devices to connect.",
            X = 1,
            Y = Pos.Bottom(banner) + 1
        };

        TableView deviceTable = new ()
        {
            Title = "Discovered Devices",
            X = 1,
            Y = Pos.Bottom (connectionStatus) + 1,
            Width = Dim.Fill (2),
            Height = 8,
            FullRowSelect = true,
            MultiSelect = false
        };
        deviceTable.Style.AlwaysShowHeaders = true;

        Button discoverDevices = new ()
        {
            Text = "_Discover Devices",
            X = 1,
            Y = Pos.Bottom (deviceTable) + 1
        };

        View connectionActions = new ()
        {
            X = 1,
            Y = Pos.Bottom (discoverDevices) + 1,
            Width = Dim.Fill (2),
            Height = Dim.Fill ()
        };

        void RemoveButtons (List<View> buttons)
        {
            foreach (View button in buttons)
            {
                connectionActions.Remove (button);
                button.Dispose ();
            }

            buttons.Clear ();
        }

        void RenderCameraButtons ()
        {
            RemoveButtons (cameraButtons);

            if (!telescope.IsTelescopeConnected)
            {
                return;
            }

            int y = telescopeButtons.Count;

            foreach (AscomDevice camera in discoveredDevices.Where (device => device.AscomDeviceType == DeviceTypes.Camera))
            {
                Button connectCamera = new ()
                {
                    Text = $"Connect _Camera: {camera.AscomDeviceName}",
                    Y = y++
                };

                connectCamera.Accepted += (_, _) =>
                {
                    telescope.ConnectCameraAsync (camera);
                    connectionStatus.Text = $"Connected to camera: {camera.AscomDeviceName}";
                };

                cameraButtons.Add (connectCamera);
                connectionActions.Add (connectCamera);
            }
        }

        void RenderTelescopeButtons ()
        {
            RemoveButtons (telescopeButtons);
            RemoveButtons (cameraButtons);

            int y = 0;

            foreach (AscomDevice device in discoveredDevices.Where (device => device.AscomDeviceType == DeviceTypes.Telescope))
            {
                Button connectTelescope = new ()
                {
                    Text = $"Connect _Telescope: {device.AscomDeviceName}",
                    Y = y++
                };

                connectTelescope.Accepted += (_, _) =>
                {
                    telescope.ConnectDeviceAsync (device);

                    if (!telescope.IsTelescopeConnected)
                    {
                        connectionStatus.Text = $"Unable to connect to telescope: {device.AscomDeviceName}";
                        return;
                    }

                    connectionStatus.Text = $"Connected to telescope: {device.AscomDeviceName}";
                    RenderCameraButtons ();
                };

                telescopeButtons.Add (connectTelescope);
                connectionActions.Add (connectTelescope);
            }
        }

        discoverDevices.Accepted += async (_, _) =>
        {
            connectionStatus.Text = "Discovering Alpaca devices...";
            await telescope.DiscoverDeviceAsync ();

            discoveredDevices = telescope.DiscoveredDevices.ToList ();
            deviceTable.Table = new EnumerableTableSource<AscomDevice> (
                discoveredDevices,
                new Dictionary<string, Func<AscomDevice, object>>
                {
                    { "Name", device => device.AscomDeviceName },
                    { "Type", device => device.AscomDeviceType?.ToString () ?? "Unknown" },
                    { "Host", device => $"{device.IpAddress}:{device.IpPort}" }
                });

            if (discoveredDevices.Count == 0)
            {
                RemoveButtons (telescopeButtons);
                RemoveButtons (cameraButtons);
                connectionStatus.Text = "Ascom devices not found in the local network...";
                return;
            }

            connectionStatus.Text = $"Found {discoveredDevices.Count} Ascom device(s).";
            RenderTelescopeButtons ();
        };

        content.Add (banner, connectionStatus, deviceTable, discoverDevices, connectionActions);

        // 👉 Add your views to `content`. See AGENTS.md for patterns + common pitfalls.

        Add (menu, content, status);
    }

    private void ShowAbout () =>
        MessageBox.Query (App!, "About", "Built with Terminal.Gui v2.\nEdit Program.cs to make it yours.", "OK");
}
