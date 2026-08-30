// -----------------------------------------------------------------------------
//  A small but complete Terminal.Gui v2 app: menu bar + status bar + interactive
//  content.  Run it:  dotnet run  (F9/menu or the status bar quits)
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

ConfigurationManager.Enable(ConfigLocations.All);
ThemeManager.Theme = "Amber Phosphor";

// Instance lifecycle — NOT static Init/Run/Shutdown:  Create() -> Run<T>() -> Dispose().
Application
    .Create()
    .Run<MainWindow>()
    .Dispose();

// `Runnable` is a full-screen, borderless root(use `Window` if you want a bordered box).
// A typical app puts a MenuBar at the top, a StatusBar at the bottom, and content between.
//
// `public` so the optional test project can construct it(scaffold it with `--WithTests`).
// Terminal.Gui views can be built and exercised headlessly — no terminal needed for logic tests.
public sealed class MainWindow : Runnable
{
    public MainWindow()
    {
        Title = "Three Body Imaging Terminal";

        // --- Menu bar -------------------------------------------------------
        // Menus is a collection of MenuBarItem; each holds MenuItems with an Action.
        MenuBar menu = new()
        {
            Menus =
            [
                new MenuBarItem("_File", [new MenuItem("_Quit", "",() => App?.RequestStop())]),
                new MenuBarItem("_Help", [new MenuItem("_About", "", ShowAbout)])
            ]
        };

        // --- Status bar(key hints) ----------------------------------------
        StatusBar status = new();
        status.Add(new Shortcut(Key.F1, "About", ShowAbout));
        status.Add(new Shortcut(Application.GetDefaultKey(Command.Quit), "Quit",() => App?.RequestStop()));

        // --- Content(laid out between the menu and status bars) -----------
        // Layout is DECLARATIVE — Pos/Dim, never hardcoded coordinates.
        View content = new()
        {
            Y = Pos.Bottom(menu),
            Width = Dim.Fill(),
            Height = Dim.Fill(status)   // fill down to(but not over) the status bar
        };

        ThreeImagingTelescope telescope = new();
        List<AscomDevice> discoveredDevices = [];
        List<View> telescopeButtons = [];
        List<View> cameraButtons = [];
        bool telemetryRefreshInProgress = false;

        Label banner = new()
        {
            Text = """                                                                                                              
			                                         _.oo.
			                 _.u[[/;:,.         .odMMMMMM'
			              .o888UU[[[/;:-.  .o@P^    MMM^
			             oN88888UU[[[/;::-.        dP^
			            dNMMNN888UU[[[/;:--.   .o@P^
		  ╺┳╸╻ ╻┏━┓┏━╸┏━╸ ┏┓ ┏━┓╺┳┓╻ ╻ ╻┏┳┓┏━┓┏━╸╻┏┓╻┏━╸                                       
		   ┃ ┣━┫┣┳┛┣╸ ┣╸  ┣┻┓┃ ┃ ┃┃┗┳┛ ┃┃┃┃┣━┫┃╺┓┃┃┗┫┃╺┓
		   ╹ ╹ ╹╹┗╸┗━╸┗━╸ ┗━┛┗━┛╺┻┛ ╹  ╹╹ ╹╹ ╹┗━┛╹╹ ╹┗━┛             				
			       .@^  YUU[[[/o@^;::---..           "The terminal"
			     oMP     ^/o@P^;:::---..
			  .dMMM    .o@^ ^;::---...
			 dMMMMMMM@^`       `^^^^
			YMMMUP^
			 ^^
""",
            X = 0,
            Y = 0
        };

        Label connectionStatus = new()
        {
            Text = "Discover Alpaca devices to connect.",
            X = 0,
            Y = Pos.Bottom(banner) + 1,
        };

        TableView deviceTable = new()
        {
            Title = "Discovered Devices",
            X = 0,
            Y = Pos.Bottom(connectionStatus) + 1,
            Width = Dim.Fill(2),
            Height = 8,
            FullRowSelect = true,
            MultiSelect = false
        };

        deviceTable.Style.AlwaysShowHeaders = true;
        deviceTable.Style.ShowHorizontalBottomLine = true;
        deviceTable.Style.ExpandLastColumn = false;

        Button discoverDevices = new()
        {
            Text = "_Discover Devices",
            X = 0,
            Y = Pos.Bottom(deviceTable) + 2,
        };

        View connectionActions = new()
        {
            X = 0,
            Y = Pos.Bottom(discoverDevices) + 1,
            Width = Dim.Percent(50),
            Height = 4
        };

        View telescopeControls = new()
        {
            X = 0,
            Y = Pos.Bottom(connectionActions),
            Width = Dim.Percent(50),
            Height = 6,
            Visible = false
        };

        Button findHome = new()
        {
            Text = "Find _Home",
            X = 0,
            Y = 0
        };

        Label azimuthLabel = new()
        {
            Text = "_Azimuth (0-360):",
            X = 0,
            Y = Pos.Bottom(findHome) + 1
        };

        TextField azimuthField = new()
        {
            X = Pos.Right(azimuthLabel) + 1,
            Y = Pos.Top(azimuthLabel),
            Width = 10
        };

        Label altitudeLabel = new()
        {
            Text = "_Altitude (0-90):",
            X = Pos.Right(azimuthField) + 2,
            Y = Pos.Top(azimuthLabel)
        };

        TextField altitudeField = new()
        {
            X = Pos.Right(altitudeLabel) + 1,
            Y = Pos.Top(altitudeLabel),
            Width = 10
        };

        Button slewToAltAz = new()
        {
            Text = "_Slew to Alt/Az",
            X = 0,
            Y = Pos.Bottom(azimuthField) + 1,
            Enabled = false
        };

        telescopeControls.Add(findHome, azimuthLabel, azimuthField, altitudeLabel, altitudeField, slewToAltAz);

        TableView telescopeTelemetryTable = new()
        {
            Title = "Live Telescope Telemetry",
            X = Pos.Right(banner),
            Y = 0,
            Width = Dim.Percent(50),
            Height = Dim.Fill(),
            FullRowSelect = true,
            MultiSelect = false,
            Visible = false
        };
        telescopeTelemetryTable.Style.AlwaysShowHeaders = true;
        telescopeTelemetryTable.Style.ShowHorizontalBottomLine = true;
        telescopeTelemetryTable.Style.ExpandLastColumn = false;

        TableView cameraInfoTable = new()
        {
            Title = "Connected Camera",
            X = Pos.Percent(50),
            Y = Pos.Bottom(discoverDevices) + 1,
            Width = Dim.Fill(),
            Height = Dim.Fill(),
            FullRowSelect = true,
            MultiSelect = false,
            Visible = false
        };

        cameraInfoTable.Style.AlwaysShowHeaders = true;
        cameraInfoTable.Style.ShowHorizontalBottomLine = true;
        cameraInfoTable.Style.ExpandLastColumn = false;

        bool TryGetSlewCoordinates(out double azimuth, out double altitude)
        {
            azimuth = 0;
            altitude = 0;

            return double.TryParse(azimuthField.Text, out azimuth)
                   && azimuth is >= 0 and <= 360
                   && double.TryParse(altitudeField.Text, out altitude)
                   && altitude is >= 0 and <= 90;
        }

        void UpdateSlewButtonState()
        {
            slewToAltAz.Enabled = telescope.CanSlewToAltAz && TryGetSlewCoordinates(out _, out _);
        }

        void RenderTelescopeTelemetry(TelescopeTelemetry telemetry)
        {
            telescopeTelemetryTable.Table = new EnumerableTableSource<KeyValuePair<string, object>>(
                [
                    new("Altitude", $"{telemetry.Altitude:F3} degrees"),
                    new("Azimuth", $"{telemetry.Azimuth:F3} degrees"),
                    new("Last Updated", telemetry.CapturedAt.ToLocalTime().ToString("T"))
                ],
                new Dictionary<string, Func<KeyValuePair<string, object>, object>>
                {
                    { "Property", property => property.Key },
                    { "Value", property => property.Value }
                });
            telescopeTelemetryTable.Visible = true;
        }

        void RefreshTelescopeTelemetry()
        {
            if(telemetryRefreshInProgress || !telescope.IsTelescopeConnected)
            {
                return;
            }

            telemetryRefreshInProgress = true;

            _ = Task.Run(telescope.GetTelescopeTelemetry).ContinueWith(telemetryTask =>
                App?.Invoke(() =>
                {
                    telemetryRefreshInProgress = false;

                    if(telemetryTask.IsCompletedSuccessfully)
                    {
                        RenderTelescopeTelemetry(telemetryTask.Result);
                        return;
                    }

                    connectionStatus.Text = $"Telescope telemetry error: {telemetryTask.Exception?.GetBaseException().Message}";
                }));
        }

        void RemoveButtons(List<View> buttons)
        {
            foreach(View button in buttons)
            {
                connectionActions.Remove(button);
                button.Dispose();
            }

            findHome.Accepted += async (_, _) =>
            {
                findHome.Enabled = false;
                connectionStatus.Text = "Finding telescope home...";
                await telescope.FindHomeAsync();
                connectionStatus.Text = "Telescope is finding home.";
            };

            azimuthField.ValueChanged += (_, _) => UpdateSlewButtonState();
            altitudeField.ValueChanged += (_, _) => UpdateSlewButtonState();

            slewToAltAz.Accepted += async (_, _) =>
            {
                if(!TryGetSlewCoordinates(out double azimuth, out double altitude))
                {
                    connectionStatus.Text = "Enter azimuth from 0 to 360 and altitude from 0 to 90.";
                    UpdateSlewButtonState();
                    return;
                }

                slewToAltAz.Enabled = false;
                connectionStatus.Text = $"Slewing to azimuth {azimuth:F3}, altitude {altitude:F3}...";
                await telescope.SlewToAltAzTaskAsync(azimuth, altitude);
                connectionStatus.Text = $"Slew started for azimuth {azimuth:F3}, altitude {altitude:F3}.";
                UpdateSlewButtonState();
            };

            buttons.Clear();
        }

        void RenderCameraButtons()
        {
            RemoveButtons(cameraButtons);

            if(!telescope.IsTelescopeConnected)
            {
                return;
            }

            int y = telescopeButtons.Count;

            foreach(AscomDevice camera in discoveredDevices.Where(device => device.AscomDeviceType == DeviceTypes.Camera))
            {

                Button connectCamera = new()
                {
                    Text = $"Connect _Camera: {camera.AscomDeviceName}",
                    Y = y++
                };


                connectCamera.Accepted +=(_, _) =>
                {
                    telescope.ConnectCameraAsync(camera);

                    if(telescope.AlpacaCamera?.Connected != true)
                    {
                        connectionStatus.Text = $"Unable to connect to camera: {camera.AscomDeviceName}";
                        return;
                    }

                    RenderCameraInfo();
                    connectionStatus.Text = $"Connected to camera: {camera.AscomDeviceName}";
                };

                cameraButtons.Add(connectCamera);
                connectionActions.Add(connectCamera);
            }
        }

        void RenderCameraInfo()
        {
            if(telescope.AlpacaCamera is not { Connected: true } camera)
            {
                return;
            }

            List<KeyValuePair<string, object>> properties =
            [
                new("BinX", camera.BinX),
                new("BinY", camera.BinY),
                new("CameraXSize", camera.CameraXSize),
                new("CameraYSize", camera.CameraYSize),
                new("CanAbortExposure", camera.CanAbortExposure),
                new("CanAsymmetricBin", camera.CanAsymmetricBin),
                new("CanGetCoolerPower", camera.CanGetCoolerPower),
                new("CanPulseGuide", camera.CanPulseGuide),
                new("CanSetCCDTemperature", camera.CanSetCCDTemperature),
                new("CanStopExposure", camera.CanStopExposure),
                new("CCDTemperature", camera.CCDTemperature),
                new("HasShutter", camera.HasShutter),
                new("ImageReady", camera.ImageReady),
                new("MaxADU", camera.MaxADU),
                new("MaxBinX", camera.MaxBinX),
                new("MaxBinY", camera.MaxBinY),
                new("NumX", camera.NumX),
                new("NumY", camera.NumY),
                new("PixelSizeX", camera.PixelSizeX),
                new("PixelSizeY", camera.PixelSizeY),
                new("StartX", camera.StartX),
                new("StartY", camera.StartY),
                new("BayerOffsetX", camera.BayerOffsetX),
                new("BayerOffsetY", camera.BayerOffsetY),
                new("CanFastReadout", camera.CanFastReadout),
                new("ExposureMax", camera.ExposureMax),
                new("ExposureMin", camera.ExposureMin),
                new("ExposureResolution", camera.ExposureResolution),
                new("Gain", camera.Gain),
                new("GainMax", camera.GainMax),
                new("GainMin", camera.GainMin),
                new("ReadoutMode", camera.ReadoutMode),
                new("SensorType", camera.SensorType)
            ];

            cameraInfoTable.Table = new EnumerableTableSource<KeyValuePair<string, object>>(
                properties,
                new Dictionary<string, Func<KeyValuePair<string, object>, object>>
                {
                    { "Property", property => property.Key },
                    { "Value", property => property.Value }
                });
            cameraInfoTable.Visible = true;
        }

        void RenderTelescopeButtons()
        {
            RemoveButtons(telescopeButtons);
            RemoveButtons(cameraButtons);

            int y = 1;

            foreach(AscomDevice device in discoveredDevices.Where(device => device.AscomDeviceType == DeviceTypes.Telescope))
            {
                Button connectTelescope = new()
                {
                    Text = $"Connect _Telescope: {device.AscomDeviceName}",
                    Y = y++
                };

                connectTelescope.Accepted +=(_, _) =>
                {
                    telescope.ConnectDeviceAsync(device);

                    if(!telescope.IsTelescopeConnected)
                    {
                        connectionStatus.Text = $"Unable to connect to telescope: {device.AscomDeviceName}";
                        return;
                    }

                    connectionStatus.Text = $"Connected to telescope: {device.AscomDeviceName}";
                    telescopeControls.Visible = true;
                    findHome.Enabled = telescope.CanFindHome;
                    UpdateSlewButtonState();
                    RefreshTelescopeTelemetry();
                    RenderCameraButtons();
                };

                telescopeButtons.Add(connectTelescope);
                connectionActions.Add(connectTelescope);
            }
        }

        discoverDevices.Accepted += async(_, _) =>
        {
            connectionStatus.Text = "Discovering Alpaca devices...";
            await telescope.DiscoverDeviceAsync();

            discoveredDevices = telescope.DiscoveredDevices.ToList();
            cameraInfoTable.Table = null;
            cameraInfoTable.Visible = false;
            telescopeTelemetryTable.Table = null;
            telescopeTelemetryTable.Visible = false;
            telescopeControls.Visible = false;
            
            deviceTable.Table = new EnumerableTableSource<AscomDevice>(
                discoveredDevices,
                new Dictionary<string, Func<AscomDevice, object>>
                {
                    { "Name", device => device.AscomDeviceName },
                    { "Type", device => device.AscomDeviceType?.ToString() ?? "Unknown" },
                    { "Host", device => $"{device.IpAddress}:{device.IpPort}" }
                });

            if(discoveredDevices.Count == 0)
            {
                RemoveButtons(telescopeButtons);
                RemoveButtons(cameraButtons);
                connectionStatus.Text = "Ascom devices not found in the local network...";
                return;
            }

            connectionStatus.Text = $"Found {discoveredDevices.Count} Ascom device(s).";
            RenderTelescopeButtons();
        };

        Initialized += (_, _) =>
            App?.AddTimeout(TimeSpan.FromSeconds(10), () =>
            {
                RefreshTelescopeTelemetry();
                return true;
            });

        content.Add(banner, connectionStatus, deviceTable, discoverDevices, connectionActions, telescopeControls, telescopeTelemetryTable, cameraInfoTable);

        // 👉 Add your views to `content`. See AGENTS.md for patterns + common pitfalls.

        Add(menu, content, status);
    }

    private void ShowAbout() =>
        MessageBox.Query(App!, "About", "Built with Terminal.Gui v2.\nEdit Program.cs to make it yours.", "OK");
}
