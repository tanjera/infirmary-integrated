using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Threading;
using Velopack;
using II;

namespace IISIM {

	public partial class Control {
		private NotificationOptions? _updateNotification;

		internal static bool ShouldShowUpdate (bool available, bool manual, II.Settings.Instance settings, Action save, DateTime now) {
			if (manual)
				return available;

			if (!available) {
				if (settings.MuteUpgrade) {
					settings.MuteUpgrade = false;
					save ();
				}
				return false;
			}

			if (!settings.MuteUpgrade)
				return true;
			if (settings.MuteUpgradeDate >= now - TimeSpan.FromDays (30))
				return false;

			settings.MuteUpgrade = false;
			save ();
			return true;
		}

		internal static void MuteUpdates (II.Settings.Instance settings, Action save, DateTime now) {
			settings.MuteUpgrade = true;
			settings.MuteUpgradeDate = now;
			save ();
		}

		internal static async Task HandleUpdateResult (bool available, bool manual, II.Settings.Instance settings,
			Action save, DateTime now, Func<Task> showUpdate, Func<Task> showNoUpdate) {
			if (ShouldShowUpdate (available, manual, settings, save, now))
				await showUpdate ();
			else if (manual && !available)
				await showNoUpdate ();
		}

		internal static async Task HandleManualUpdateCheck<T> (Func<Task<T?>> checkUpdate,
			Func<T, Task> showUpdate, Func<Task> showNoUpdate, Action<Exception> logError) where T : class {
			T? update;
			try {
				update = await checkUpdate ();
			} catch (Exception ex) {
				logError (ex);
				update = null;
			}

			if (update is null)
				await showNoUpdate ();
			else
				await showUpdate (update);
		}

		private async Task PresentUpdate (App app, Action updateNow, bool updateEnabled = true) {
			await Dispatcher.UIThread.InvokeAsync (() => ShowUpdateCard (app.Language.Localize, updateNow, updateEnabled,
				() => MuteUpdates (app.Settings, app.Settings.Save, DateTime.Now)));
		}

		internal void ShowUpdateCard (Func<string, string> localize, Action updateNow, bool updateEnabled, Action mute) {
			if (!Dispatcher.UIThread.CheckAccess ()) {
				Dispatcher.UIThread.Post (() => ShowUpdateCard (localize, updateNow, updateEnabled, mute));
				return;
			}

			_updateNotification?.Dismiss?.Invoke ();
			List<NotificationAction> actions = new () {
				new (localize ("UPGRADE:DownloadInstall"), updateNow, updateEnabled),
				new (localize ("UPGRADE:Later"), () => { }),
				new (localize ("UPGRADE:Mute"), mute)
			};
            
			_updateNotification = new NotificationOptions {
				Title = localize ("UPGRADE:UpdateTitle"),
				Message = localize ("UPGRADE:UpdateAvailable"),
				StyleClass = "upgrade",
				AutoDismiss = false,
				Actions = actions
			};
			ShowNotification (_updateNotification);
		}

		internal void ShowNoUpdateNotification (Func<string, string> localize) {
			if (!Dispatcher.UIThread.CheckAccess ()) {
				Dispatcher.UIThread.Post (() => ShowNoUpdateNotification (localize));
				return;
			}

			if (!this.IsVisible)
				this.Show ();

			ShowNotification (new NotificationOptions {
				Title = localize ("UPGRADE:Upgrade"),
				Message = localize ("UPGRADE:NoUpdateAvailable"),
				StyleClass = "noUpdate"
			});
		}

		/// <summary>
		/// Cached Velopack update manager, created once from the configured feed URL.
		/// Null when the install isn't Velopack-managed.
		/// </summary>
		private UpdateManager? _veloUpdateManager;

		/// <summary>
		/// Updates already downloaded and waiting to be applied (from the "Update Now" button).
		/// </summary>
		private UpdateInfo? _pendingVelopackUpdates;

		/// <summary>
		/// Cancellation token source for the in-flight Velopack download.
		/// </summary>
		private CancellationTokenSource? _veloDownloadCts;

		/// <summary>
		/// True while a Velopack download is running, to prevent double downloads.
		/// </summary>
		private bool _veloDownloadInProgress;

		/// <summary>
		/// True when Velopack updates are enabled (a feed URL is configured).
		/// </summary>
		public bool VelopackEnabled {
			get => !String.IsNullOrWhiteSpace (II.Settings.Instance.VelopackFeedUrl);
		}

		/// <summary>
		/// Localize a key, returning an empty string if the app instance is unavailable.
		/// </summary>
		private string Localize (string key) =>
			Instance?.Language.Localize (key) ?? String.Empty;

		/// <summary>
		/// Velopack update check at startup. Performs a silent check, applies mute handling,
		/// and shows a notification card when an update is available.
		/// </summary>
		public async Task InitUpgradeVelopack () {
			if (!VelopackEnabled)
				return;

			App app = Instance!; // VelopackEnabled guarantees a non-null instance
			try {
				_veloUpdateManager ??= new UpdateManager (II.Settings.Instance.VelopackFeedUrl);

				// Velopack updates only apply to Velopack-managed installs.
				if (!_veloUpdateManager.IsInstalled) {
					_veloUpdateManager = null;
					return;
				}

				// An update was applied in a previous run: ask the user to relaunch
				if (_veloUpdateManager.UpdatePendingRestart is not null) {
					await VelopackRestartPrompt ();
					return;
				}

				UpdateInfo? info = await Task.Run (() => _veloUpdateManager.CheckForUpdates ());

				UpdateManager manager = _veloUpdateManager;
				await HandleUpdateResult (info is not null, false, app.Settings, app.Settings.Save, DateTime.Now, async () => {
					UpdateInfo update = info!;
					_pendingVelopackUpdates = update;
					await PresentUpdate (app, () => StartVelopackDownload (manager, update));
				}, () => Task.CompletedTask);
			} catch (Exception ex) {
				Debug.WriteLine ($"Velopack startup update check failed: {ex.Message}");
			}
		}

		/// <summary>
		/// Velopack update check for the manual "Check for updates" menu action.
		/// </summary>
		public async Task CheckUpgradeVelopack () {
			App? app = Instance;
			if (app is null)
				return;

			UpdateManager? selectedManager = null;
			await HandleManualUpdateCheck (
				async () => {
					if (!VelopackEnabled)
						return null;

					_veloUpdateManager ??= new UpdateManager (II.Settings.Instance.VelopackFeedUrl);
					UpdateManager manager = _veloUpdateManager;
					if (!manager.IsInstalled) {
						_veloUpdateManager = null;
						return null;
					}

					selectedManager = manager;
					return await Task.Run (() => manager.CheckForUpdates ());
				},
				async update => {
					UpdateManager manager = selectedManager!;
					await HandleUpdateResult (true, true, app.Settings, app.Settings.Save, DateTime.Now, async () => {
						_pendingVelopackUpdates = update;
						await PresentUpdate (app, () => StartVelopackDownload (manager, update));
					}, () => Task.CompletedTask);
				},
				() => HandleUpdateResult (false, true, app.Settings, app.Settings.Save, DateTime.Now,
					() => Task.CompletedTask, () => {
						ShowNoUpdateNotification (app.Language.Localize);
						return Task.CompletedTask;
					}),
				ex => Debug.WriteLine ($"Velopack update check failed: {ex.Message}"));
		}

		/// <summary>
		/// Handles the "Update Now" decision by downloading and applying the pending Velopack update.
		/// </summary>
		public void VelopackUpdateNow () {
			if (!VelopackEnabled || _veloUpdateManager is null || !_veloUpdateManager.IsInstalled) {
				Debug.WriteLine ("Velopack update is unavailable for this installation.");
				return;
			}

			if (_pendingVelopackUpdates is null)
				return;

			if (_veloDownloadInProgress)
				return; // A download is already running

			_ = VelopackDownloadAndApply (_pendingVelopackUpdates);
		}

		private void StartVelopackDownload (UpdateManager manager, UpdateInfo info) {
			if (!_veloDownloadInProgress)
				_ = VelopackDownloadAndApply (manager, info);
		}

		internal static async Task RunUpdateDownload (Func<Task> download, CancellationToken cancellation,
			Func<Task<bool>> promptRestart, Action apply, Func<Exception, Task> showError) {
			try {
				await download ();
				if (!cancellation.IsCancellationRequested && await promptRestart ())
					apply ();
			} catch (OperationCanceledException) {
				// The pending update remains available for a later attempt.
			} catch (Exception ex) {
				await showError (ex);
			}
		}

		internal static Action ConfigureProgressCancellation (Window window, Button cancel, CancellationTokenSource cancellation) {
			bool closingFromCode = false;
			cancel.Click += (_, _) => {
				cancel.IsEnabled = false;
				cancellation.Cancel ();
			};
			window.Closing += (_, _) => {
				cancel.IsEnabled = false;
				if (!closingFromCode)
					cancellation.Cancel ();
			};
			return () => {
				if (!window.IsVisible)
					return;
				closingFromCode = true;
				window.Close ();
			};
		}

		/// <summary>
		/// Downloads the pending Velopack updates (with a progress window), then prompts
		/// the user to restart and applies them via Velopack.
		/// </summary>
		private Task VelopackDownloadAndApply (UpdateInfo info) =>
			_veloUpdateManager is null ? Task.CompletedTask : VelopackDownloadAndApply (_veloUpdateManager, info);

		private async Task VelopackDownloadAndApply (UpdateManager manager, UpdateInfo info) {
			_veloDownloadInProgress = true;
			var cts = new CancellationTokenSource ();
			_veloDownloadCts = cts;

			var progressBar = new ProgressBar {
				Minimum = 0,
				Maximum = 100,
				Value = 0,
				HorizontalAlignment = HorizontalAlignment.Stretch,
				Margin = new Thickness (0, 0, 0, 10),
			};

			var btnCancel = new Button {
				Content = Localize ("BUTTON:Cancel"),
				HorizontalAlignment = HorizontalAlignment.Center,
				Padding = new Thickness (20, 6),
			};
			var window = new Window {
				Title = Localize ("UPGRADE:Updating"),
				Content = new StackPanel {
					Spacing = 0,
					Children = {
						new TextBlock {
							Text = Localize ("UPGRADE:Downloading"),
							Margin = new Thickness (0, 0, 0, 8),
						},
						progressBar,
						btnCancel,
					},
				},
				Width = 360,
				Height = 140,
				SizeToContent = SizeToContent.Manual,
				WindowStartupLocation = WindowStartupLocation.CenterScreen,
				CanResize = false,
			};

			Action closeProgress = ConfigureProgressCancellation (window, btnCancel, cts);

			try {
				await Dispatcher.UIThread.InvokeAsync (() => {
					window.Activate ();
					if (!this.IsVisible)
						this.Show ();
					window.Show ();
				});

				await RunUpdateDownload (async () => {
					await Task.Run (() => manager.DownloadUpdatesAsync (info,
						progress => Dispatcher.UIThread.Post (() => progressBar.Value = progress), cts.Token));
					await Dispatcher.UIThread.InvokeAsync (closeProgress);
				}, cts.Token, VelopackRestartPrompt,
					() => manager.ApplyUpdatesAndRestart (info.TargetFullRelease, new string[0]), async ex => {
					await Dispatcher.UIThread.InvokeAsync (() => {
						closeProgress ();
						var dlgError = new DialogMessage (Instance) {
							Title = Localize ("UPGRADE:Upgrade"),
							Message = $"{Localize ("UPGRADE:UpdateAvailable")}\n{ex.Message}",
							Indicator = DialogMessage.Indicators.Error,
							Option = DialogMessage.Options.Ok,
						};
						dlgError.Activate ();
						if (!this.IsVisible)
							this.Show ();
						return dlgError.AsyncShow (this);
					});
				});
			} finally {
				await Dispatcher.UIThread.InvokeAsync (closeProgress);
				_veloDownloadCts = null;
				_veloDownloadInProgress = false;
				cts.Dispose ();
			}
		}

		/// <summary>
		/// Prompts the user to relaunch the app to finish applying a Velopack update.
		/// Returns true when the user accepted the restart.
		/// </summary>
		private async Task<bool> VelopackRestartPrompt () {
			var dlg = new DialogMessage (Instance) {
				Title = Localize ("UPGRADE:Upgrade"),
				Message = Localize ("UPGRADE:RestartNeeded"),
				Indicator = DialogMessage.Indicators.Information,
				Option = DialogMessage.Options.YesNo,
			};
			DialogMessage.Responses? response = await Dispatcher.UIThread.InvokeAsync (() => {
				dlg.Activate ();
				if (!this.IsVisible)
					this.Show ();
				return dlg.AsyncShow (this);
			});
			return response == DialogMessage.Responses.Yes;
		}
	}
}