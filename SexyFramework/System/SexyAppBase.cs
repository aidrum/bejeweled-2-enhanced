using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
//using Microsoft.Devices;
//using Microsoft.Phone.Tasks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;

namespace Sexy
{
    public/*internal*/ partial class SexyAppBase : SexyAppBaseInterface, ButtonListener, DialogListener, IDisposable
    {
        public static bool UseLiveServers { get; protected set; }

        public static string mLanguage
        {
            get
            {
                return Constants.Language.ToString();
            }
        }

        public bool WantsToExit { get; set; }

        private double requestedMusicVolume;
        // Native 0x0015b134/0x0015b140 retain the app's full double even
        // though the backend mixer receives a single-precision volume.
        public double mMusicVolume
        {
            get
            {
                return requestedMusicVolume;
            }
            set
            {
                requestedMusicVolume = value;
                mMusicInterface.SetVolume((float)value);
            }
        }

        public virtual void GotoInterfaceState(int state)
        {
        }

        internal virtual void NewGame()
        {
        }

        /// <summary>
        /// Port addition (ultrawide): which widget takes a touch at (x, y) (screen coordinates) where there's
        /// no widget, if any (WidgetManager.GetWidgetAt). None by default.
        /// </summary>
        public virtual Widget GetUncoveredTouchWidget(int x, int y)
        {
            return null;
        }

        public virtual void PlaySample(int theSoundNum)
        {
            PlaySample(theSoundNum, 0);
        }

        public virtual void PlaySample(int theSoundNum, int thePan)
        {
            PlaySample(theSoundNum, thePan, false);
        }

        public virtual SoundInstance PlaySample(int theSoundNum, int thePan, bool looping)
        {
            if (mSoundManager == null)
            {
                return null;
            }
            SoundInstance soundInstance = mSoundManager.GetSoundInstance((uint)theSoundNum);
            if (soundInstance != null)
            {
                if (thePan != 0)
                {
                    soundInstance.SetPan(thePan);
                }
                soundInstance.Play(looping);
            }
            return soundInstance;
        }

        /// <summary>
        /// The layout's short side wide in portrait, its long side in landscape (the original's vf13 swap of
        /// mWidth/mHeight, portrait being orientations 1 and 2).
        /// </summary>
        internal static void GetWidthHeightForOrientation(UI_ORIENTATION theOrientation, ref int theWidth, ref int theHeight)
        {
            bool aLandscape = theOrientation == UI_ORIENTATION.UI_ORIENTATION_LANDSCAPE_LEFT || theOrientation == UI_ORIENTATION.UI_ORIENTATION_LANDSCAPE_RIGHT;
            theWidth = aLandscape ? Constants.BackBufferSize.Y : Constants.BackBufferSize.X;
            theHeight = aLandscape ? Constants.BackBufferSize.X : Constants.BackBufferSize.Y;
        }

        public SexyAppBase(Main m)
        {
            SexyAppBase.UseLiveServers = true;
            SexyAppBase.XnaGame = m;
            gSexyAppBase = this;
            mProdName = "ProductName";
            mShutdown = false;
            mInterfaceOrientation = UI_ORIENTATION.UI_ORIENTATION_PORTRAIT; // Bookworm starts portrait (Peggle: landscape left)
            mPaused = false;
            mLoaded = false;
            mLoadingFailed = false;
            mAutoStartLoadingThread = true;
            mLoadingThreadStarted = false;
            mLoadingThreadCompleted = false;
            mInitialized = false;
            mMusicEnabled = true;
            mContentManager = m.Content;
            SexyAppBase.GetWidthHeightForOrientation(mInterfaceOrientation, ref mWidth, ref mHeight);
            mWidgetManager = new WidgetManager(this);
            mResourceManager = new ResourceManager(this);
            mSoundManager = new XNASoundManager(this);
            mMusicInterface = new StreamMusicInterface();
            mMusicInterface.SetDefaultFadeIn(0f);
            mMusicInterface.SetDefaultFadeOut(0.006f);
            mMusicVolume = 0.85;
            mSfxVolume = 0.85;
            applicationStoragePath = m.FetchApplicationStoragePath();
        }

        ~SexyAppBase()
        {
            Dispose(false);
        }

        public virtual void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            gSexyAppBase = null;
        }

        public bool EraseFile(string theFileName)
        {
            bool result;
            try
            {
                //IsolatedStorageFile userStoreForApplication = IsolatedStorageFile.GetUserStoreForApplication();
                if (Common.FileExists(theFileName))
                {
                    Common.DeleteFile(theFileName);
                    if (Common.FileExists(theFileName))
                    {
                        result = false;
                    }
                    else
                    {
                        result = true;
                    }
                }
                else
                {
                    result = true;
                }
            }
            catch (Exception ex)
            {
                string message = ex.Message;
                result = false;
            }
            return result;
        }

        public void SetBoolean(string theId, bool theValue)
        {
            if (mBoolProperties.ContainsKey(theId))
            {
                mBoolProperties[theId] = theValue;
                return;
            }
            mBoolProperties.Add(theId, theValue);
        }

        public void SetInteger(string theId, int theValue)
        {
            if (mIntProperties.ContainsKey(theId))
            {
                mIntProperties[theId] = theValue;
                return;
            }
            mIntProperties.Add(theId, theValue);
        }

        public int GetInteger(string theId, int theDefault)
        {
            if (mIntProperties.ContainsKey(theId))
            {
                return mIntProperties[theId];
            }
            return theDefault;
        }

        public void SetDouble(string theId, double theValue)
        {
            if (mDoubleProperties.ContainsKey(theId))
            {
                mDoubleProperties[theId] = theValue;
                return;
            }
            mDoubleProperties.Add(theId, theValue);
        }

        public virtual void Init()
        {
            mWidgetManager.Resize(mWidth, mHeight);
            InitHook();
        }

        public virtual void InitHook()
        {
        }

        public virtual void SaveGame()
        {
        }

        public void StartLoadingThread()
        {
            if (!mLoadingThreadStarted)
            {
                new Thread(new ThreadStart(LoadingThreadProcStub))
                {
                    IsBackground = true
                }.Start();
                mLoadingThreadStarted = true;
            }
        }

        public void LoadingThreadProcStub()
        {
            LoadingThreadProc(); 
            mLoadingThreadCompleted = true;
        }

        public virtual void LoadingThreadProc()
        {
        }

        public virtual void LoadingThreadCompleted()
        {
        }

        public virtual IEnumerable<bool> LoadingThreadAfterWorks()
        {
            yield return true;
        }

        public bool FileExists(string filename)
        {
            //IsolatedStorageFile userStoreForApplication = IsolatedStorageFile.GetUserStoreForApplication();
            return Common.FileExists(filename);
        }

        public void UpdateInput()
        {
            InputController.HandleTouchInput();
        }

        public void UpdateAudio()
        {
            mSoundManager.Update();
            mMusicInterface.Update();
        }

        public bool UpdateApp()
        {
            UpdateAudio();
            UpdateInput();
            if (SexyAppBase.FirstRun && ShowRunWhenLockedMessage())
            {
                SexyAppBase.FirstRun = false;
            }
            DoUpdateFrames();
            return true;
        }

        protected virtual bool ShowRunWhenLockedMessage()
        {
            return true;
        }

        public virtual void AppEnteredBackground()
        {
        }

        public virtual bool DoUpdateFrames()
        {
            mUpdateCount++;
            if (mLoadingThreadCompleted && !mLoaded)
            {
                if (mLoadingThreadAfterWorksSteps == null) 
                {
                    mLoadingThreadAfterWorksSteps = LoadingThreadAfterWorks();
                    mLoadingThreadAfterWorksEnumerator = mLoadingThreadAfterWorksSteps.GetEnumerator();
                }
                if (!mLoadingThreadAfterWorksEnumerator.MoveNext()) 
                {
                    LoadingThreadCompleted();
                    mLoaded = true;
                }
            }
            UpdateFrames();
            return true;
        }

        protected virtual void ShowUpdateMessage()
        {
        }

        public virtual void UpdateFrames()
        {
            if (wantToShowUpdateMessage)
            {
                ShowUpdateMessage();
            }
            mWidgetManager.UpdateFrame();
        }

        public virtual void DrawGame(GameTime gameTime)
        {
            GlobalStaticVars.g.BeginFrame();
            mWidgetManager.DrawScreen();
            GlobalStaticVars.g.EndFrame();
        }

        // Host display canvas; native game dimensions need not change when a
        // port fills the space surrounding its original aspect ratio.
        public virtual TRect DisplayRect => new TRect(0,0,mWidth,mHeight);

        public void DeviceOrientationChanged(UI_ORIENTATION toOrientation)
        {
        }

        public virtual void InterfaceOrientationChanged(UI_ORIENTATION toOrientation)
        {
            nextOrientation = new UI_ORIENTATION?(toOrientation);
            if (mIsOrientationLocked)
            {
                return;
            }
            SexyAppBase.GetWidthHeightForOrientation(toOrientation, ref mWidth, ref mHeight);
            Constants.Landscape = OrientationIsLandscape(toOrientation);
            mWidgetManager.Resize(mWidth, mHeight);
            mWidgetManager.InterfaceOrientationChanged(toOrientation);
            mInterfaceOrientation = toOrientation;
            Main.NeedToSetUpOrientationMatrix(toOrientation);
            XnaGame.InterfaceRotated();
            Graphics.OrientationChanged();
        }

        /// <summary>
        /// Port addition: the desktop's stand-in for turning the device (F9). It flips between portrait and
        /// landscape left, if the app allows that orientation now (as iOS asked ShouldAutorotateTo...).
        /// </summary>
        /// <summary>
        /// Port addition: the window was resized or the device turned (Main.UpdateLayout) and the layout gets
        /// this new size (Constants.RelayoutFor: another height, and the width when the design changes). The base switches the game's
        /// size; a game also lays its screens out again here. Returns false to be asked again later (e.g. while
        /// the interface is moving).
        /// </summary>
        public virtual bool ApplyLayout(Microsoft.Xna.Framework.Point theSize)
        {
            Constants.BackBufferSize = theSize;
            SexyAppBase.GetWidthHeightForOrientation(mInterfaceOrientation, ref mWidth, ref mHeight);
            mWidgetManager.Resize(mWidth, mHeight);
            return true;
        }

        public bool OrientationIsLandscape(UI_ORIENTATION orientation)
        {
            return orientation == UI_ORIENTATION.UI_ORIENTATION_LANDSCAPE_LEFT || orientation == UI_ORIENTATION.UI_ORIENTATION_LANDSCAPE_RIGHT;
        }

        public virtual void AccelerometerDidAccelerate(double timestamp, double ax, double ay, double az)
        {
        }

        public bool Is3DAccelerated()
        {
            return true;
        }

        public double GetMusicVolume()
        {
            return mMusicVolume;
        }

        public virtual void SetMusicVolume(double theVolume)
        {
            mMusicVolume = theVolume;
        }

        public double GetSfxVolume()
        {
            return mSfxVolume;
        }

        public virtual void SetSfxVolume(double theVolume)
        {
            mSfxVolume = theVolume;
            mSoundManager.SetVolume(theVolume);
        }

        public void EnableMusic(bool enable)
        {
            mMusicEnabled = enable;
        }

        public virtual void ModalOpen()
        {
        }

        public virtual void ModalClose()
        {
        }

        public void SafeDeleteWidget(Widget theWidget)
        {
            theWidget.Dispose();
        }

        public virtual bool KillDialog(int theDialogId, bool removeWidget, bool deleteWidget)
        {
            if (mDialogMap.ContainsKey(theDialogId))
            {
                Dialog dialog = mDialogMap[theDialogId];
                Debug.Log(DebugType.Debug, $"{GetType()}: KillDialog : {dialog.GetType()}");
                mDialogList.Remove(dialog);
                mDialogMap.Remove(theDialogId);
                if (removeWidget || deleteWidget)
                {
                    mWidgetManager.RemoveWidget(dialog);
                }
                if (dialog.IsModal())
                {
                    ModalClose();
                    mWidgetManager.RemoveBaseModal(dialog);
                }
                if (deleteWidget)
                {
                    SafeDeleteWidget(dialog);
                }
                return true;
            }
            return false;
        }

        public virtual void ShowResourceError(bool boolean)
        {
        }

        public virtual void Start()
        {
            if (mAutoStartLoadingThread)
            {
                StartLoadingThread();
            }
        }

        public virtual bool KillDialog(int theDialogId)
        {
            return KillDialog(theDialogId, true, true);
        }

        public virtual bool KillDialog(Dialogs theDialogId)
        {
            return KillDialog((int)theDialogId);
        }

        public virtual bool KillDialog(Dialog theDialog)
        {
            return KillDialog(theDialog.mId);
        }

        public virtual void AddDialog(int theDialogId, Dialog theDialog)
        {
            KillDialog(theDialogId);
            Debug.Log(DebugType.Debug, $"{GetType()}: AddDialog : {theDialog.GetType()}");
            if (theDialog.mWidth == 0)
            {
                int num = mWidth / 2;
                theDialog.Resize((mWidth - num) / 2, mHeight / 5, num, theDialog.GetPreferredHeight(num));
            }
            mDialogMap.Add(theDialogId, theDialog);
            mDialogList.AddLast(theDialog);
            mWidgetManager.AddWidget(theDialog);
            if (theDialog.IsModal())
            {
                mWidgetManager.AddBaseModal(theDialog);
                ModalOpen();
            }
        }

        public void AddDialog(Dialog theDialog)
        {
            AddDialog(theDialog.mId, theDialog);
        }

        public virtual Dialog DoDialog(Dialog theDialog, int theDialogId)
        {
            KillDialog(theDialogId);
            AddDialog(theDialogId, theDialog);
            return theDialog;
        }

        public virtual int GetDialogCount()
        {
            return Enumerable.Count<KeyValuePair<int, Dialog>>(mDialogMap);
        }

        public virtual Dialog GetDialog(int theDialogId)
        {
            foreach (KeyValuePair<int, Dialog> keyValuePair in mDialogMap)
            {
                if (keyValuePair.Key == theDialogId)
                {
                    return keyValuePair.Value;
                }
            }
            return null;
        }

        public Dialog GetDialog(Dialogs theDialogId)
        {
            return GetDialog((int)theDialogId);
        }

        public void SetString(string theId, string theValue)
        {
            if (mStringProperties.ContainsKey(theId))
            {
                mStringProperties[theId] = theValue;
                return;
            }
            mStringProperties.Add(theId, theValue);
        }

        public string GetString(string theId, string theDefault)
        {
            if (mStringProperties.ContainsKey(theId))
            {
                return mStringProperties[theId];
            }
            return theDefault;
        }

        public string GetString(string theId)
        {
            if (mStringProperties.ContainsKey(theId))
            {
                return mStringProperties[theId];
            }
            return "";
        }

        public double GetLoadingThreadProgress()
        {
            if (mLoaded)
            {
                return 1.0;
            }
            if (!mLoadingThreadStarted)
            {
                return 0.0;
            }
            return Math.Min(1.0, (double)mCompletedLoadingThreadTasks / Math.Max(1, mNumLoadingThreadTasks));
        }

        /// <summary>SexyAppBase::HSLToRGB: h/s/l in 0..255; returns 0xFFRRGGBB.</summary>
        public int HSLToRGB(int h, int s, int l)
        {
            int r, g, b;
            double v = (l < 128) ? (l * (255 + s) / 255) : (l + s - l * s / 255);
            int m = (int)(2 * l - v);
            int sextant = 6 * h / 256;
            int mid1 = (int)(m + (v - m) * ((h - sextant * 256 / 6) * 6) / 255.0);
            if (mid1 > 255)
            {
                mid1 = 255;
            }
            int mid2 = (int)(v - (v - m) * ((h - sextant * 256 / 6) * 6) / 255.0);
            if (mid2 < 0)
            {
                mid2 = 0;
            }
            switch (sextant)
            {
                case 1: r = mid2; g = (int)v; b = m; break;
                case 2: r = m; g = (int)v; b = mid1; break;
                case 3: r = m; g = mid2; b = (int)v; break;
                case 4: r = mid1; g = m; b = (int)v; break;
                case 5: r = (int)v; g = m; b = mid2; break;
                default: r = (int)v; g = mid1; b = m; break;
            }
            return unchecked((int)0xFF000000) | (r << 16) | (g << 8) | b;
        }

        public virtual void LeftTrialMode()
        {
        }

        /// <summary>SexyAppBase::WriteBytesToFile: writes raw bytes (relative to applicationStoragePath).</summary>
        public bool WriteBytesToFile(string theFileName, byte[] theData, int theDataLen)
        {
            lock (saveStateLock)
            {
                try
                {
                    string fullName = Path.Combine(applicationStoragePath, theFileName);
                    string dir = Path.GetDirectoryName(fullName);
                    if (!string.IsNullOrEmpty(dir))
                    {
                        Directory.CreateDirectory(dir);
                    }
                    using (var fileStream = File.Create(fullName))
                    {
                        fileStream.Write(theData, 0, theDataLen);
                    }
                }
                catch (Exception)
                {
                    return false;
                }
                return true;
            }
        }

        public bool WriteBufferToFile(string theFileName, Buffer theBuffer)
        {
            lock (saveStateLock)
            {
                try
                {
                    string directoryCombined = Path.Combine(applicationStoragePath, Path.GetDirectoryName(theFileName));
                    if (!Directory.Exists(directoryCombined))
                    {
                        Directory.CreateDirectory(directoryCombined);
                    }
                    using (var fileStream = File.Create(Path.Combine(applicationStoragePath, theFileName)))
                    {
                        fileStream.Write(theBuffer.Data, 0, theBuffer.GetDataLen());
                    }
                }
                catch (Exception ex)
                {
                    string message = ex.Message;
                    return false;
                }
                return true;
            }
        }

        public bool ReadBufferFromFile(string theFileName, ref Buffer theBuffer, bool dontWriteToDemo)
        {
            lock (saveStateLock)
            {
                try
                {
                    string fileNameCombined = Path.Combine(applicationStoragePath, theFileName);
                    if (!File.Exists(fileNameCombined))
                    {
                        return false;
                    }
                    theBuffer.Data = File.ReadAllBytes(fileNameCombined);
                }
                catch (Exception ex)
                {
                    string message = ex.Message;
                    return false;
                }
                return true;
            }
        }

        private void TransformTouch(_Touch touch)
        {
        }

        public void TouchBegan(_Touch touch)
        {
            mWidgetManager.TouchBegan(touch);
        }

        public void TouchMoved(_Touch touch)
        {
            mWidgetManager.TouchMoved(touch);
        }

        public void TouchEnded(_Touch touch)
        {
            mWidgetManager.TouchEnded(touch);
        }

        public void TouchesCanceled()
        {
            mWidgetManager.TouchesCanceled();
        }

        public void ShakeBegan(double timestamp)
        {
        }

        public void ShakeEnded(double timestamp)
        {
        }

        public void ShakeCancelled(double timestamp)
        {
        }

        public virtual void BuyGame()
        {
        }

        public void ShowUpdateRequiredMessage()
        {
            wantToShowUpdateMessage = true;
        }

        public virtual void DialogButtonPress(int theDialogId, int theButtonId)
        {
            if (theButtonId == 1000)
            {
                ButtonPress(2000 + theDialogId);
                return;
            }
            if (theButtonId == 1001)
            {
                ButtonPress(3000 + theDialogId);
            }
        }

        public virtual void DialogButtonDepress(int theDialogId, int theButtonId)
        {
            if (theButtonId == 1000)
            {
                ButtonDepress(2000 + theDialogId);
                return;
            }
            if (theButtonId == 1001)
            {
                ButtonDepress(3000 + theDialogId);
            }
        }

        public virtual void ButtonPress(int theId)
        {
        }

        public virtual void ButtonPress(int theId, int theClickCount)
        {
        }

        public virtual void ButtonDepress(int theId)
        {
        }

        public void ButtonDownTick(int theId)
        {
        }

        public void ButtonMouseEnter(int theId)
        {
        }

        public void ButtonMouseLeave(int theId)
        {
        }

        public void ButtonMouseMove(int theId, int theX, int theY)
        {
        }

        public virtual void GotFocus()
        {
        }

        public virtual void LostFocus()
        {
        }

        public virtual void Tombstoned()
        {
        }

        public UI_ORIENTATION GetOrientation()
        {
            return mInterfaceOrientation;
        }

        public virtual bool ShouldAutorotateToInterfaceOrientation(UI_ORIENTATION theOrientation)
        {
            return !mIsOrientationLocked;
        }

        /// <summary>
        /// The orientations the app allows now, as an iOS mask (1 &lt;&lt; UI_ORIENTATION; 0x1e = all four).
        /// </summary>
        public virtual int GetSupportedOrientations()
        {
            return 0x1e;
        }

        public virtual void WriteToRegistry()
        {
            RegistryWriteInteger("MusicVolume", (int)(GetMusicVolume() * 100.0));
            RegistryWriteInteger("SfxVolume", (int)(GetSfxVolume() * 100.0));
            RegistryWriteInteger("Muted", mMuteCount > 0 ? 1 : 0);
            RegistryWriteInteger("InProgress", 0);
        }


        [System.Diagnostics.CodeAnalysis.SuppressMessage("Warning", "CA1416")]
        public void DoVibration(TimeSpan vibrationTime)
        {
            try
            {
#if ANDROID
                if (Android.OS.Build.VERSION.SdkInt >= Android.OS.BuildVersionCodes.S)
                {
                    var vibratorManager = (Android.OS.VibratorManager)Android.App.Application.Context.GetSystemService(Android.Content.Context.VibratorManagerService);
                    var vibrator = vibratorManager.DefaultVibrator;
                    vibrator.Vibrate(Android.OS.VibrationEffect.CreateOneShot((long)vibrationTime.TotalMilliseconds, Android.OS.VibrationEffect.DefaultAmplitude));
                }
#pragma warning disable CS0618
                else if (Android.OS.Build.VERSION.SdkInt >= Android.OS.BuildVersionCodes.O)
                {
                    var vibrator = (Android.OS.Vibrator)Android.App.Application.Context.GetSystemService(Android.Content.Context.VibratorService);
                    vibrator.Vibrate(Android.OS.VibrationEffect.CreateOneShot((long)vibrationTime.TotalMilliseconds, Android.OS.VibrationEffect.DefaultAmplitude));
                }
                else
                {
                    // API < 26
                    var vibrator = (Android.OS.Vibrator)Android.App.Application.Context.GetSystemService(Android.Content.Context.VibratorService);
                    vibrator.Vibrate((long)vibrationTime.TotalMilliseconds);
                }
#pragma warning restore CS0618
#else
                throw new NotImplementedException("DoVibration: no vibrator in this platform");
#endif
            }
            catch (Exception e) 
            {
                Debug.OutputDebug(e);
            }
            //VibrateController @default = VibrateController.Default;
            //@default.Start(TimeSpan.FromMilliseconds(500.0));
        }

        public virtual void Shutdown()
        {
            // As SexyAppBase::Shutdown: the settings (volumes etc.) are saved on the way out.
            if (!mShutdown && mReadFromRegistry)
            {
                WriteToRegistry();
            }
            mShutdown = true;
        }

        public void LockOrientation(bool theFlag)
        {
            if (theFlag)
            {
                GraphicsState.mGraphicsDeviceManager.SupportedOrientations = SexyAppBase.XnaGame.Window.CurrentOrientation;
            }
            else
            {
                GraphicsState.mGraphicsDeviceManager.SupportedOrientations = Constants.SupportedOrientations;
            }
            GraphicsState.mGraphicsDeviceManager.PreferredBackBufferWidth = Constants.ScreenWidth;
            GraphicsState.mGraphicsDeviceManager.PreferredBackBufferHeight = Constants.ScreenHeight;
            GraphicsState.mGraphicsDeviceManager.ApplyChanges();
        }

        protected void ProcessSafeDeleteList()
        {
        }

        public virtual void MoviePlayerContentPreloadDidFinish(bool succeeded)
        {
        }

        public virtual void MoviePlayerPlaybackDidFinish()
        {
        }

        public bool PlayMovie(VideoType video, MovieScalingMode theMOVIESCALINGMODE, MovieControllMode theMOVIECONTROLMODE, SexyColor sexyColor)
        {
            bool flag = true;
            try
            {
                if (video == VideoType.Credits)
                {
                    //SexyAppBase.VideoPlayer.Media = new Uri("Content/video/credits.wmv", 2);
                    //SexyAppBase.VideoPlayer.Location = 1;
                    //SexyAppBase.VideoPlayer.Controls = 31;
                    //SexyAppBase.VideoPlayer.Show();
                }
            }
            catch (Exception ex)
            {
                string message = ex.Message;
                flag = false;
                GotFocus();
            }
            MoviePlayerContentPreloadDidFinish(flag);
            return flag;
        }

        public bool IsLandscape()
        {
            return mInterfaceOrientation == UI_ORIENTATION.UI_ORIENTATION_LANDSCAPE_LEFT || mInterfaceOrientation == UI_ORIENTATION.UI_ORIENTATION_LANDSCAPE_RIGHT;
        }

        public bool IsPortrait()
        {
            return !IsLandscape();
        }

        /// <summary>Opens a web link in the system browser (or the platform's store app). Returns false if that failed.</summary>
        public virtual bool OpenURL(string theURL)
        {
            try
            {
                if (Main.OpenUrlHandler != null)
                {
                    Main.OpenUrlHandler(theURL);
                    return true;
                }
                System.Diagnostics.ProcessStartInfo info;
                if (OperatingSystem.IsWindows())
                {
                    info = new System.Diagnostics.ProcessStartInfo(theURL) { UseShellExecute = true };
                }
                else
                {
                    info = new System.Diagnostics.ProcessStartInfo(OperatingSystem.IsMacOS() ? "open" : "xdg-open") { UseShellExecute = false };
                    info.ArgumentList.Add(theURL);
                }
                using (System.Diagnostics.Process.Start(info))
                {
                }
                return true;
            }
            catch (Exception e)
            {
                Debug.Log(DebugType.Error, "OpenURL failed for " + theURL + ": " + e.Message);
                return false;
            }
        }

        /// <summary>
        /// Port addition (controller): the game's turn with the pad each update (Back has already gone to
        /// BackButtonPress). False when it doesn't use it.
        /// </summary>
        public virtual bool GamePadUpdate(Microsoft.Xna.Framework.Input.GamePadState thePad, Microsoft.Xna.Framework.Input.GamePadState thePrevPad)
        {
            return false;
        }

        /// <summary>Port addition: the mouse moved or clicked, or a touch began (hides keyboard/controller selectors).</summary>
        public virtual void PointerInputUsed()
        {
        }

        /// <summary>Port addition: a TV remote's Menu button (Main.MenuRequested).</summary>
        public virtual void MenuButtonPress()
        {
        }

        public virtual bool BackButtonPress()
        {
            if (!mLoadingThreadCompleted)
            {
                WantsToExit = true;
            }
            return mWidgetManager.BackButtonPress();
        }

        public virtual void AppExit()
        {
            WantsToExit = true;
            Shutdown();
        }

        public static bool IsInTrialMode
        {
            get
            {
                return Main.IsInTrialMode;
            }
        }

        private const double VIBRATION_DURATION = 500.0;

        public static Main XnaGame;

        protected UI_ORIENTATION? nextOrientation;

        public static object SplashScreenDrawLock = new object();

        public static bool FirstRun;

        public SexyAppBase gSexyAppBase;

        public string mCompanyName;

        public string mFullCompanyName;

        public string mProdName;

        public string mTitle;

        public int mWidth;

        public int mHeight;

        public UI_ORIENTATION mInterfaceOrientation;

        public bool mMusicEnabled;

        public double mSfxVolume;

        public bool mShutdown;

        public bool mInitialized;

        public MusicInterface mMusicInterface;

        public WidgetManager mWidgetManager;

        public ResourceManager mResourceManager;

        public ContentManager mContentManager;

        /// <summary>Set after a resource group finishes loading, so input queued during loading is dropped.</summary>
        public static bool mUpdateAllowInputTimeStamp;

        /// <summary>
        /// Loads an image file from Content (SexyApp alpha masks "name_" are merged in).
        /// Returns null when the file does not exist.
        /// </summary>
        public virtual Image GetImage(string theFileName, bool commitBits)
        {
            Microsoft.Xna.Framework.Graphics.Texture2D texture = ImageFileLoader.Load(GlobalStaticVars.g.GraphicsDevice, theFileName);
            if (texture == null)
            {
                return null;
            }
            texture.Name = theFileName;
            return new Image(texture);
        }

        public SoundManager mSoundManager;

        public bool mPaused;

        public bool mAutoStartLoadingThread;

        public bool mLoadingThreadStarted;

        public bool mLoadingThreadCompleted;

        public bool mLoaded;

        public bool mLoadingFailed;

        public bool mIsOrientationLocked;

        public int mUpdateCount;

        public Dictionary<int, Dialog> mDialogMap = new Dictionary<int, Dialog>();

        public int mUpdateAppDepth;

        public int mNumLoadingThreadTasks;

        public int mMuteCount;

        private Dictionary<string, Image> mRegisteredImages = new Dictionary<string, Image>();

        public Dictionary<string, string> mStringProperties = new Dictionary<string, string>();

        public Dictionary<string, List<string>> mStringVectorProperties = new Dictionary<string, List<string>>();

        public Dictionary<string, bool> mBoolProperties = new Dictionary<string, bool>();

        public Dictionary<string, int> mIntProperties = new Dictionary<string, int>();

        public Dictionary<string, double> mDoubleProperties = new Dictionary<string, double>();

        public bool mReadFromRegistry;

        public LinkedList<Dialog> mDialogList = new LinkedList<Dialog>();

        public int mCompletedLoadingThreadTasks;

        private static Random rand = new Random(DateTime.UtcNow.Millisecond);

        //public static MediaPlayerLauncher VideoPlayer = new MediaPlayerLauncher();

        protected bool wantToShowUpdateMessage;

        protected FrameCounter mFrameCounter = new FrameCounter();

        protected bool mDebugScreenEnabled;

        public bool mDebugKeysEnabled;

        private IEnumerable<bool> mLoadingThreadAfterWorksSteps;

        private IEnumerator<bool> mLoadingThreadAfterWorksEnumerator;

        public ScreenScales mScreenScales = new ScreenScales();

        /// <summary>Port: the colour the frame is cleared to, seen in the letterbox around the layout (Main.Draw).</summary>
        public Microsoft.Xna.Framework.Color mClearColor = Microsoft.Xna.Framework.Color.Black;

        public readonly string applicationStoragePath;

        public object saveStateLock = new object();
    }

    public enum UI_ORIENTATION
    {
        UI_ORIENTATION_UNKNOWN,
        UI_ORIENTATION_PORTRAIT,
        UI_ORIENTATION_PORTRAIT_UPSIDE_DOWN,
        UI_ORIENTATION_LANDSCAPE_LEFT,
        UI_ORIENTATION_LANDSCAPE_RIGHT,
        UI_ORIENTATION_FACE_UP,
        UI_ORIENTATION_FACE_DOWN
    }
}
