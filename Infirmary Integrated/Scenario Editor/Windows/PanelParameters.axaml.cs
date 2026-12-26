/* Infirmary Integrated Scenario Editor
 * By Ibi Keller (Tanjera), (c) 2023
 */

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;

using II;
using II.Localization;

using IISE.Controls;

namespace IISE.Windows {

    public partial class PanelParameters : UserControl {
        public IISIM.App? Instance;
        
        /* Pointer to main data structure for the scenario, patient, devices, etc. */
        public Scenario.Step? Step;
        public Physiology? Physiology;

        public PanelParameters (IISIM.App? app) {
            Instance = app;
            
            InitializeComponent ();

            UpdateThemeMenuChecks ();

            DataContext = this;

            _ = InitView ();
        }

        private void InitializeComponent () {
            AvaloniaXamlLoader.Load (this);
        }

        public async Task SetStep (Scenario.Step? step) {
            Step = step;
            Physiology = Step?.Physiology;

            await UpdateView ();
        }

        private Task InitView () {
            
            // Localize menu items
            MenuItem menuFile = this.GetControl<MenuItem> ("menuFile");
            MenuItem menuNew = this.GetControl<MenuItem> ("menuNew");
            MenuItem menuLoad = this.GetControl<MenuItem> ("menuLoad");
            MenuItem menuSave = this.GetControl<MenuItem> ("menuSave");
            MenuItem menuSaveAs = this.GetControl<MenuItem> ("menuSaveAs");
            MenuItem menuExit = this.GetControl<MenuItem> ("menuExit");
            MenuItem menuEdit = this.GetControl<MenuItem> ("menuEdit");
            MenuItem menuView = this.GetControl<MenuItem> ("menuView");
            MenuItem menuTheme = this.GetControl<MenuItem> ("menuTheme");
            MenuItem menuThemeSystem = this.GetControl<MenuItem> ("menuThemeSystem");
            MenuItem menuThemeLight = this.GetControl<MenuItem> ("menuThemeLight");
            MenuItem menuThemeDark = this.GetControl<MenuItem> ("menuThemeDark");

            menuFile.Header = Localize ("SE:MenuFile");
            menuNew.Header = Localize ("SE:MenuNew");
            menuLoad.Header = Localize ("SE:MenuLoad");
            menuSave.Header = Localize ("SE:MenuSave");
            menuSaveAs.Header = Localize ("SE:MenuSaveAs");
            menuExit.Header = Localize ("SE:MenuExit");
            menuEdit.Header = Localize ("SE:MenuEdit");
            menuView.Header = Localize ("SE:MenuView");
            menuTheme.Header = Localize ("SE:MenuTheme");
            menuThemeSystem.Header = Localize ("SE:MenuThemeSystem");
            menuThemeLight.Header = Localize ("SE:MenuThemeLight");
            menuThemeDark.Header = Localize ("SE:MenuThemeDark");

            // Localize labels
            Label lblActiveStep = this.GetControl<Label> ("lblActiveStep");
            Label lblBasicVitalSigns = this.GetControl<Label> ("lblVitalSigns");
            Label lblAdvancedHemodynamics = this.GetControl<Label> ("lblAdvancedHemodynamics");
            Label lblRespiratoryProfile = this.GetControl<Label> ("lblRespiratoryProfile");
            Label lblCardiacProfile = this.GetControl<Label> ("lblCardiacProfile");
            Label lblPacerIPPM = this.GetControl<Label> ("lblPacerIPPM");
            Label lblPacerTCP = this.GetControl<Label> ("lblPacerTCP");
            Label lblObstetricProfile = this.GetControl<Label> ("lblObstetricProfile");
            CheckBox chkClampVitals = this.GetControl<CheckBox> ("chkClampVitals");

            lblActiveStep.Content = String.Format ($"{Localize("SE:ActiveStep")}:");
            lblBasicVitalSigns.Content = Localize ("PE:VitalSigns");
            lblAdvancedHemodynamics.Content = Localize ("PE:AdvancedHemodynamics");
            lblRespiratoryProfile.Content = Localize ("PE:RespiratoryProfile");
            lblCardiacProfile.Content = Localize ("PE:CardiacProfile");
            lblPacerIPPM.Content = Localize ("PE:ImplantedPacemaker");
            lblPacerTCP.Content = Localize ("PE:TranscutaneousPacemaker");
            lblObstetricProfile.Content = Localize ("PE:ObstetricProfile");
            chkClampVitals.Content = Localize ("PE:UseDefaultVitalSignRanges");
            
            // Populate enum string lists for readable display
            List<string> cardiacRhythms = new List<string> (),
                respiratoryRhythms = new List<string> (),
                pulmonaryRhythms = new List<string> (),
                ippmModes = new List<string> (),
                ippmResponseModes = new List<string> (),
                cardiacAxes = new List<string> (),
                fetalHeartRhythms = new List<string> ();

            if (Instance?.Language is not null) {
                foreach (CardiacRhythms.Values v in Enum.GetValues (typeof (CardiacRhythms.Values)))
                    cardiacRhythms.Add (Instance.Language.Localize( CardiacRhythms.LookupString (v)) ?? "");

                foreach (Respiratory_Rhythms.Values v in Enum.GetValues (typeof (Respiratory_Rhythms.Values)))
                    respiratoryRhythms.Add (Instance.Language.Localize(Respiratory_Rhythms.LookupString (v)) ?? "");

                foreach (PulmonaryArteryRhythms.Values v in Enum.GetValues (typeof (PulmonaryArteryRhythms.Values)))
                    pulmonaryRhythms.Add (Instance.Language.Localize(PulmonaryArteryRhythms.LookupString (v)) ?? "");

                foreach (ImplantedPacemakerModes.Values v in Enum.GetValues (typeof (ImplantedPacemakerModes.Values)))
                    ippmModes.Add (Instance.Language.Localize(ImplantedPacemakerModes.LookupString (v)) ?? "");
                
                foreach (ImplantedPacemakerResponseModes.Values v in Enum.GetValues (typeof (ImplantedPacemakerResponseModes.Values)))
                    ippmResponseModes.Add (Instance.Language.Localize(ImplantedPacemakerResponseModes.LookupString (v)) ?? "");
                
                foreach (Cardiac_Axes.Values v in Enum.GetValues (typeof (Cardiac_Axes.Values)))
                    cardiacAxes.Add (Instance.Language.Localize(Cardiac_Axes.LookupString (v)) ?? "");

                foreach (FetalHeart_Rhythms.Values v in Enum.GetValues (typeof (FetalHeart_Rhythms.Values)))
                    fetalHeartRhythms.Add (Instance.Language.Localize(FetalHeart_Rhythms.LookupString (v)) ?? "");
            }

            // Find all controls and attach to reference
            PropertyBP pbpNBP = this.GetControl<PropertyBP> ("pbpNBP");
            PropertyBP pbpABP = this.GetControl<PropertyBP> ("pbpABP");
            PropertyBP pbpPBP = this.GetControl<PropertyBP> ("pbpPBP");

            PropertyCheck pchkMechanicallyVentilated = this.GetControl<PropertyCheck> ("pchkMechanicallyVentilated");
            PropertyCheck pchkPulsusParadoxus = this.GetControl<PropertyCheck> ("pchkPulsusParadoxus");
            PropertyCheck pchkPulsusAlternans = this.GetControl<PropertyCheck> ("pchkPulsusAlternans");
            PropertyCheck pchkElectricalAlternans = this.GetControl<PropertyCheck> ("pchkElectricalAlternans");
            PropertyCheck pchkBifidPWave = this.GetControl<PropertyCheck> ("pchkBifidPWave");

            PropertyDouble pdblT = this.GetControl<PropertyDouble> ("pdblT");
            PropertyDouble pdblCO = this.GetControl<PropertyDouble> ("pdblCO");
            PropertyDouble pdblSystolicAmplitude = this.GetControl<PropertyDouble> ("pdblSystolicAmplitude");
            PropertyDouble pdblDiastolicAmplitude = this.GetControl<PropertyDouble> ("pdblDiastolicAmplitude");
            PropertyDouble pdblQRSInterval = this.GetControl<PropertyDouble> ("pdblQRSInterval");
            PropertyDouble pdblQTcInterval = this.GetControl<PropertyDouble> ("pdblQTcInterval");
            PropertyDouble pdblInspiratoryRatio = this.GetControl<PropertyDouble> ("pdblInspiratoryRatio");
            PropertyDouble pdblExpiratoryRatio = this.GetControl<PropertyDouble> ("pdblExpiratoryRatio");

            PropertyECGAmplitude pecgPAmplitude = this.GetControl<PropertyECGAmplitude> ("pecgPAmplitude");
            PropertyECGAmplitude pecgP2Amplitude = this.GetControl<PropertyECGAmplitude> ("pecgP2Amplitude");
            PropertyECGAmplitude pecgQAmplitude = this.GetControl<PropertyECGAmplitude> ("pecgQAmplitude");
            PropertyECGAmplitude pecgRAmplitude = this.GetControl<PropertyECGAmplitude> ("pecgRAmplitude");
            PropertyECGAmplitude pecgSAmplitude = this.GetControl<PropertyECGAmplitude> ("pecgSAmplitude");
            PropertyECGAmplitude pecgR2Amplitude = this.GetControl<PropertyECGAmplitude> ("pecgR2Amplitude");
            PropertyECGAmplitude pecgTAmplitude = this.GetControl<PropertyECGAmplitude> ("pecgTAmplitude");
            
            PropertyECGSegment pecgSTSegment = this.GetControl<PropertyECGSegment> ("pecgSTSegment");

            PropertyEnum penmCardiacRhythms = this.GetControl<PropertyEnum> ("penmCardiacRhythms");
            PropertyEnum penmRespiratoryRhythms = this.GetControl<PropertyEnum> ("penmRespiratoryRhythms");
            PropertyEnum penmIPPMPacingMode = this.GetControl<PropertyEnum> ("penmIPPMPacingMode");
            PropertyEnum penmIPPMSensingMode = this.GetControl<PropertyEnum> ("penmIPPMSensingMode");
            PropertyEnum penmIPPMResponseMode = this.GetControl<PropertyEnum> ("penmIPPMResponseMode");

            PropertyEnum penmCardiacAxis = this.GetControl<PropertyEnum> ("penmCardiacAxis");
            PropertyEnum penmPACatheterRhythm = this.GetControl<PropertyEnum> ("penmPACatheterRhythm");
            PropertyEnum penmFetalHeartRhythm = this.GetControl<PropertyEnum> ("penmFetalHeartRhythm");

            PropertyInt pintHR = this.GetControl<PropertyInt> ("pintHR");
            PropertyInt pintRR = this.GetControl<PropertyInt> ("pintRR");
            PropertyInt pintSPO2 = this.GetControl<PropertyInt> ("pintSPO2");
            PropertyInt pintETCO2 = this.GetControl<PropertyInt> ("pintETCO2");
            PropertyInt pintCVP = this.GetControl<PropertyInt> ("pintCVP");
            PropertyInt pintICP = this.GetControl<PropertyInt> ("pintICP");
            PropertyInt pintIAP = this.GetControl<PropertyInt> ("pintIAP");
            
            PropertyInt pintIPPMSetRate = this.GetControl<PropertyInt> ("pintIPPMSetRate");
            PropertyInt pintIPPMCaptureAtrial = this.GetControl<PropertyInt> ("pintIPPMCaptureAtrial");
            PropertyInt pintIPPMCaptureVentricular = this.GetControl<PropertyInt> ("pintIPPMCaptureVentricular");

            PropertyInt pintTCPCaptureThreshold = this.GetControl<PropertyInt> ("pintTCPCaptureThreshold");
            
            PropertyInt pintFHR = this.GetControl<PropertyInt> ("pintFHR");
            PropertyInt pintFHRVariability = this.GetControl<PropertyInt> ("pintFHRVariability");
            PropertyInt pintUCFreq = this.GetControl<PropertyInt> ("pintUCFreq");
            PropertyInt pintUCDur = this.GetControl<PropertyInt> ("pintUCDur");
            PropertyInt pintUCIntensity = this.GetControl<PropertyInt> ("pintUCIntensity");
            PropertyInt pintUCResting = this.GetControl<PropertyInt> ("pintUCResting");

            // Initiate controls for editing Patient values
            pbpNBP.Init (PropertyBP.Keys.NSBP, 5, 0, 300, 5, 0, 200);
            pbpABP.Init (PropertyBP.Keys.ASBP, 5, 0, 300, 5, 0, 200);
            pbpPBP.Init (PropertyBP.Keys.PSP, 5, 0, 200, 5, 0, 200);

            pchkMechanicallyVentilated.Init (PropertyCheck.Keys.MechanicallyVentilated);
            pchkPulsusParadoxus.Init (PropertyCheck.Keys.PulsusParadoxus);
            pchkPulsusAlternans.Init (PropertyCheck.Keys.PulsusAlternans);
            pchkElectricalAlternans.Init (PropertyCheck.Keys.ElectricalAlternans);
            pchkBifidPWave.Init (PropertyCheck.Keys.BifidPWave);

            pdblT.Init (PropertyDouble.Keys.T, 0.2, 0, 100);
            pdblCO.Init (PropertyDouble.Keys.CO, 0.1, 0, 20);
            pdblSystolicAmplitude.Init (PropertyDouble.Keys.SystolicAmplitude, 0.1, -5.0, 5.0);
            pdblDiastolicAmplitude.Init (PropertyDouble.Keys.DiastolicAmplitude, 0.1, -5.0, 5.0);
            pdblQRSInterval.Init (PropertyDouble.Keys.QRSInterval, 0.02, 0.04, 0.4);
            pdblQTcInterval.Init (PropertyDouble.Keys.QTcInterval, 0.02, 0.2, 0.8);
            pdblInspiratoryRatio.Init (PropertyDouble.Keys.RRInspiratoryRatio, 0.1, 0.1, 10);
            pdblExpiratoryRatio.Init (PropertyDouble.Keys.RRExpiratoryRatio, 0.1, 0.1, 10);

            pecgPAmplitude.Init (PropertyECGAmplitude.Keys.PAmplitude);
            pecgP2Amplitude.Init (PropertyECGAmplitude.Keys.P2Amplitude);
            pecgQAmplitude.Init (PropertyECGAmplitude.Keys.QAmplitude);
            pecgRAmplitude.Init (PropertyECGAmplitude.Keys.RAmplitude);
            pecgSAmplitude.Init (PropertyECGAmplitude.Keys.SAmplitude);
            pecgR2Amplitude.Init (PropertyECGAmplitude.Keys.R2Amplitude);
            pecgTAmplitude.Init (PropertyECGAmplitude.Keys.TAmplitude);
            
            pecgSTSegment.Init (PropertyECGSegment.Keys.STElevation);

            penmCardiacRhythms.Init (PropertyEnum.Keys.Cardiac_Rhythms,
                Enum.GetNames (typeof (CardiacRhythms.Values)), cardiacRhythms);
            penmRespiratoryRhythms.Init (PropertyEnum.Keys.Respiratory_Rhythms,
                Enum.GetNames (typeof (Respiratory_Rhythms.Values)), respiratoryRhythms);
            penmPACatheterRhythm.Init (PropertyEnum.Keys.PACatheter_Rhythms,
                Enum.GetNames (typeof (PulmonaryArteryRhythms.Values)), pulmonaryRhythms);
            penmIPPMPacingMode.Init (PropertyEnum.Keys.IPPMPacingMode,
                Enum.GetNames (typeof (ImplantedPacemakerModes.Values)), ippmModes);
            penmIPPMSensingMode.Init (PropertyEnum.Keys.IPPMSensingMode,
                Enum.GetNames (typeof (ImplantedPacemakerModes.Values)), ippmModes);
            penmIPPMResponseMode.Init (PropertyEnum.Keys.IPPMResponseMode,
                Enum.GetNames (typeof (ImplantedPacemakerResponseModes.Values)), ippmResponseModes);
            penmCardiacAxis.Init (PropertyEnum.Keys.Cardiac_Axis,
                Enum.GetNames (typeof (Cardiac_Axes.Values)), cardiacAxes);
            penmFetalHeartRhythm.Init (PropertyEnum.Keys.FetalHeart_Rhythms,
                Enum.GetNames (typeof (FetalHeart_Rhythms.Values)), fetalHeartRhythms);

            pintHR.Init (PropertyInt.Keys.HR, 5, 0, 500);
            pintRR.Init (PropertyInt.Keys.RR, 2, 0, 100);
            pintSPO2.Init (PropertyInt.Keys.SPO2, 2, 0, 100);
            pintICP.Init (PropertyInt.Keys.ICP, 1, -100, 100);
            pintIAP.Init (PropertyInt.Keys.IAP, 1, -100, 100);
            pintIPPMSetRate.Init (PropertyInt.Keys.ImplantedPacemakerSetRate, 5, 0, 200);
            pintIPPMCaptureAtrial.Init (PropertyInt.Keys.ImplantedPacemakerCaptureAtrial, 5, 0, 100);
            pintIPPMCaptureVentricular.Init (PropertyInt.Keys.ImplantedPacemakerCaptureVentricular, 5, 0, 100);
            pintTCPCaptureThreshold.Init (PropertyInt.Keys.PacerIPPMCapture, 5, 0, 200);
            pintETCO2.Init (PropertyInt.Keys.ETCO2, 2, 0, 100);
            pintCVP.Init (PropertyInt.Keys.CVP, 1, -100, 100);
            pintFHR.Init (PropertyInt.Keys.FHR, 5, 0, 500);
            pintFHRVariability.Init (PropertyInt.Keys.ObstetricFHRVariability, 5, 0, 80);
            pintUCFreq.Init (PropertyInt.Keys.ObstetricContractionFrequency, 30, 60, 600);
            pintUCDur.Init (PropertyInt.Keys.ObstetricContractionDuration, 10, 30, 600);
            pintUCIntensity.Init (PropertyInt.Keys.ObstetricContractionIntensity, 5, 0, 100);
            pintUCResting.Init (PropertyInt.Keys.ObstetricUterineRestingTone, 5, 0, 100);

            pbpNBP.PropertyChanged += UpdatePhysiology;
            pbpABP.PropertyChanged += UpdatePhysiology;
            pbpPBP.PropertyChanged += UpdatePhysiology;

            pchkMechanicallyVentilated.PropertyChanged += UpdatePhysiology;
            pchkPulsusParadoxus.PropertyChanged += UpdatePhysiology;
            pchkPulsusAlternans.PropertyChanged += UpdatePhysiology;
            pchkElectricalAlternans.PropertyChanged += UpdatePhysiology;
            pchkBifidPWave.PropertyChanged += UpdatePhysiology;

            pdblT.PropertyChanged += UpdatePhysiology;
            pdblCO.PropertyChanged += UpdatePhysiology;
            pdblSystolicAmplitude.PropertyChanged += UpdatePhysiology;
            pdblDiastolicAmplitude.PropertyChanged += UpdatePhysiology;
            pdblQRSInterval.PropertyChanged += UpdatePhysiology;
            pdblQTcInterval.PropertyChanged += UpdatePhysiology;
            pdblInspiratoryRatio.PropertyChanged += UpdatePhysiology;
            pdblExpiratoryRatio.PropertyChanged += UpdatePhysiology;
            
            pecgPAmplitude.PropertyChanged += UpdatePhysiology;
            pecgP2Amplitude.PropertyChanged += UpdatePhysiology;
            pecgQAmplitude.PropertyChanged += UpdatePhysiology;
            pecgRAmplitude.PropertyChanged += UpdatePhysiology;
            pecgSAmplitude.PropertyChanged += UpdatePhysiology;
            pecgR2Amplitude.PropertyChanged += UpdatePhysiology;
            pecgTAmplitude.PropertyChanged += UpdatePhysiology;
            
            pecgSTSegment.PropertyChanged += UpdatePhysiology;

            penmCardiacRhythms.PropertyChanged += UpdatePhysiology;
            penmRespiratoryRhythms.PropertyChanged += UpdatePhysiology;
            penmPACatheterRhythm.PropertyChanged += UpdatePhysiology;
            penmIPPMPacingMode.PropertyChanged += UpdatePhysiology;
            penmIPPMSensingMode.PropertyChanged += UpdatePhysiology;
            penmIPPMResponseMode.PropertyChanged += UpdatePhysiology;
            penmCardiacAxis.PropertyChanged += UpdatePhysiology;
            penmFetalHeartRhythm.PropertyChanged += UpdatePhysiology;

            penmCardiacRhythms.PropertyChanged += UpdateCardiacRhythm;
            penmRespiratoryRhythms.PropertyChanged += UpdateRespiratoryRhythm;
            penmPACatheterRhythm.PropertyChanged += UpdatePACatheterRhythm;

            pintICP.PropertyChanged += UpdatePhysiology;
            pintIAP.PropertyChanged += UpdatePhysiology;
            pintHR.PropertyChanged += UpdatePhysiology;
            pintRR.PropertyChanged += UpdatePhysiology;
            pintSPO2.PropertyChanged += UpdatePhysiology;
            pintETCO2.PropertyChanged += UpdatePhysiology;
            pintCVP.PropertyChanged += UpdatePhysiology;
            
            pintIPPMSetRate.PropertyChanged += UpdatePhysiology;
            pintIPPMCaptureAtrial.PropertyChanged += UpdatePhysiology;
            pintIPPMCaptureVentricular.PropertyChanged += UpdatePhysiology;
            
            pintTCPCaptureThreshold.PropertyChanged += UpdatePhysiology;
            
            pintFHR.PropertyChanged += UpdatePhysiology;
            pintFHRVariability.PropertyChanged += UpdatePhysiology;
            pintUCFreq.PropertyChanged += UpdatePhysiology;
            pintUCDur.PropertyChanged += UpdatePhysiology;
            pintUCIntensity.PropertyChanged += UpdatePhysiology;
            pintUCResting.PropertyChanged += UpdatePhysiology;

            return Task.CompletedTask;

            // Local function to localize strings, must be below the return statement
            string? Localize (string s)
                => Instance?.Language?.Localize (s);
        }

        private void UpdatePhysiology (object? sender, PropertyInt.PropertyIntEventArgs e) {
            if (Physiology != null) {
                switch (e.Key) {
                    default: break;
                    case PropertyInt.Keys.HR: Physiology.HR = e.Value; break;
                    case PropertyInt.Keys.RR: Physiology.RR = e.Value; break;
                    case PropertyInt.Keys.ETCO2: Physiology.ETCO2 = e.Value; break;
                    case PropertyInt.Keys.SPO2: Physiology.SPO2 = e.Value; break;
                    case PropertyInt.Keys.CVP: Physiology.CVP = e.Value; break;
                    case PropertyInt.Keys.ICP: Physiology.ICP = e.Value; break;
                    case PropertyInt.Keys.IAP: Physiology.IAP = e.Value; break;
                    
                    case PropertyInt.Keys.ImplantedPacemakerSetRate: Physiology.ImplantedPacemakerSetRate = e.Value; break;
                    case PropertyInt.Keys.ImplantedPacemakerCaptureAtrial: Physiology.ImplantedPacemakerCaptureAtrial = e.Value; break;
                    case PropertyInt.Keys.ImplantedPacemakerCaptureVentricular: Physiology.ImplantedPacemakerCaptureVentricular = e.Value; break;
                    
                    case PropertyInt.Keys.TranscutaneousPacemakerCaptureThreshold: Physiology.TranscutaneousPacemakerCaptureThreshold = e.Value; break;
                    
                    case PropertyInt.Keys.FHR: Physiology.FetalHR = e.Value; break;
                    case PropertyInt.Keys.ObstetricFHRVariability: Physiology.ObstetricFetalRateVariability = e.Value; break;
                    case PropertyInt.Keys.ObstetricContractionFrequency: Physiology.ObstetricContractionFrequency = e.Value; break;
                    case PropertyInt.Keys.ObstetricContractionDuration: Physiology.ObstetricContractionDuration = e.Value; break;
                    case PropertyInt.Keys.ObstetricContractionIntensity: Physiology.ObstetricContractionIntensity = e.Value; break;
                    case PropertyInt.Keys.ObstetricUterineRestingTone: Physiology.ObstetricUterineRestingTone = e.Value; break;
                }
            }
        }

        private void UpdatePhysiology (object? sender, PropertyDouble.PropertyDoubleEventArgs e) {
            if (Physiology != null) {
                switch (e.Key) {
                    default: break;
                    case PropertyDouble.Keys.T: Physiology.T = e.Value ?? 0d; break;
                    case PropertyDouble.Keys.CO: Physiology.CO = e.Value ?? 0d; break;
                    case PropertyDouble.Keys.SystolicAmplitude: Physiology.SystolicAmplitude = e.Value ?? 0d; break;
                    case PropertyDouble.Keys.DiastolicAmplitude: Physiology.DiastolicAmplitude = e.Value ?? 0d; break;
                    case PropertyDouble.Keys.QRSInterval: Physiology.QRSInterval = e.Value ?? 0d; break;
                    case PropertyDouble.Keys.QTcInterval: Physiology.QTcInterval = e.Value ?? 0d; break;
                    case PropertyDouble.Keys.RRInspiratoryRatio: Physiology.RRIEI = e.Value ?? 0d; break;
                    case PropertyDouble.Keys.RRExpiratoryRatio: Physiology.RRIEE = e.Value ?? 0d; break;
                }
            }
        }

        private void UpdatePhysiology (object? sender, PropertyBP.PropertyIntEventArgs e) {
            if (Physiology != null) {
                switch (e.Key) {
                    default: break;
                    case PropertyBP.Keys.NSBP: Physiology.NSBP = e.Value ?? 0; break;
                    case PropertyBP.Keys.NDBP: Physiology.NDBP = e.Value ?? 0; break;
                    case PropertyBP.Keys.NMAP: Physiology.NMAP = e.Value ?? 0; break;
                    case PropertyBP.Keys.ASBP: Physiology.ASBP = e.Value ?? 0; break;
                    case PropertyBP.Keys.ADBP: Physiology.ADBP = e.Value ?? 0; break;
                    case PropertyBP.Keys.AMAP: Physiology.AMAP = e.Value ?? 0; break;
                    case PropertyBP.Keys.PSP: Physiology.PSP = e.Value ?? 0; break;
                    case PropertyBP.Keys.PDP: Physiology.PDP = e.Value ?? 0; break;
                    case PropertyBP.Keys.PMP: Physiology.PMP = e.Value ?? 0; break;
                }
            }
        }

        private void UpdatePhysiology (object? sender, PropertyEnum.PropertyEnumEventArgs e) {
            if (e.Value != null && Physiology != null) {
                switch (e.Key) {
                    default: break;

                    case PropertyEnum.Keys.IPPMPacingMode:
                        Physiology.ImplantedPacemakerPacingMode.Value = (ImplantedPacemakerModes.Values)Enum.Parse (typeof (ImplantedPacemakerModes.Values), e.Value);
                        break;
                    
                    case PropertyEnum.Keys.IPPMSensingMode:
                        Physiology.ImplantedPacemakerSensingMode.Value = (ImplantedPacemakerModes.Values)Enum.Parse (typeof (ImplantedPacemakerModes.Values), e.Value);
                        break;
                    
                    case PropertyEnum.Keys.IPPMResponseMode:
                        Physiology.ImplantedPacemakerResponseMode.Value = (ImplantedPacemakerResponseModes.Values)Enum.Parse (typeof (ImplantedPacemakerResponseModes.Values), e.Value);
                        break;
                    
                    case PropertyEnum.Keys.Cardiac_Axis:
                        Physiology.CardiacAxis.Value = (Cardiac_Axes.Values)Enum.Parse (typeof (Cardiac_Axes.Values), e.Value);
                        break;

                    case PropertyEnum.Keys.Cardiac_Rhythms:
                        Physiology.CardiacRhythm.Value = (CardiacRhythms.Values)Enum.Parse (typeof (CardiacRhythms.Values), e.Value);
                        break;

                    case PropertyEnum.Keys.Respiratory_Rhythms:
                        Physiology.RespiratoryRhythm.Value = (Respiratory_Rhythms.Values)Enum.Parse (typeof (Respiratory_Rhythms.Values), e.Value);
                        break;

                    case PropertyEnum.Keys.PACatheter_Rhythms:
                        Physiology.PulmonaryArteryPlacement.Value = (PulmonaryArteryRhythms.Values)Enum.Parse (typeof (PulmonaryArteryRhythms.Values), e.Value);
                        break;

                    case PropertyEnum.Keys.FetalHeart_Rhythms:
                        Physiology.ObstetricFetalHeartRhythm.Value = (FetalHeart_Rhythms.Values)Enum.Parse (typeof (FetalHeart_Rhythms.Values), e.Value);
                        break;
                }
            }
        }

        private void UpdatePhysiology (object? sender, PropertyList.PropertyListEventArgs e) {
            if (e.Values != null && Physiology != null) {
                switch (e.Key) {
                    default: break;
                }
            }
        }

        private void UpdatePhysiology (object? sender, PropertyCheck.PropertyCheckEventArgs e) {
            if (Physiology != null) {
                switch (e.Key) {
                    default: break;
                    case PropertyCheck.Keys.PulsusParadoxus: Physiology.PulsusParadoxus = e.Value; break;
                    case PropertyCheck.Keys.PulsusAlternans: Physiology.PulsusAlternans = e.Value; break;
                    case PropertyCheck.Keys.ElectricalAlternans: Physiology.ElectricalAlternans = e.Value; break;
                    case PropertyCheck.Keys.BifidPWave: Physiology.BifidPWave = e.Value; break;
                    case PropertyCheck.Keys.MechanicallyVentilated: Physiology.MechanicallyVentilated = e.Value; break;
                }
            }
        }

        private void UpdatePhysiology (object? sender, PropertyECGAmplitude.PropertyECGEventArgs e) {
            if (Physiology != null) {
                switch (e.Key) {
                    default: break;
                    case PropertyECGAmplitude.Keys.PAmplitude: Physiology.PAmplitude = e.Values ?? new double [] { 1d, 1d, 1d, 1d, 1d, 1d, 1d, 1d, 1d, 1d, 1d, 1d }; break;
                    case PropertyECGAmplitude.Keys.P2Amplitude: Physiology.P2Amplitude = e.Values ?? new double [] { 1d, 1d, 1d, 1d, 1d, 1d, 1d, 1d, 1d, 1d, 1d, 1d }; break;
                    case PropertyECGAmplitude.Keys.QAmplitude: Physiology.QAmplitude = e.Values ?? new double [] { 1d, 1d, 1d, 1d, 1d, 1d, 1d, 1d, 1d, 1d, 1d, 1d }; break;
                    case PropertyECGAmplitude.Keys.RAmplitude: Physiology.RAmplitude = e.Values ?? new double [] { 1d, 1d, 1d, 1d, 1d, 1d, 1d, 1d, 1d, 1d, 1d, 1d }; break;
                    case PropertyECGAmplitude.Keys.SAmplitude: Physiology.SAmplitude = e.Values ?? new double [] { 1d, 1d, 1d, 1d, 1d, 1d, 1d, 1d, 1d, 1d, 1d, 1d }; break;
                    case PropertyECGAmplitude.Keys.R2Amplitude: Physiology.R2Amplitude = e.Values ?? new double [] { 1d, 1d, 1d, 1d, 1d, 1d, 1d, 1d, 1d, 1d, 1d, 1d }; break;
                    case PropertyECGAmplitude.Keys.TAmplitude: Physiology.TAmplitude = e.Values ?? new double [] { 1d, 1d, 1d, 1d, 1d, 1d, 1d, 1d, 1d, 1d, 1d, 1d }; break;
                }
            }
        }
        private void UpdatePhysiology (object? sender, PropertyECGSegment.PropertyECGEventArgs e) {
            if (Physiology != null) {
                switch (e.Key) {
                    default: break;
                    case PropertyECGSegment.Keys.STElevation: Physiology.STElevation = e.Values ?? new double [] { 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d }; break;
                }
            }
        }

        private void UpdateCardiacRhythm (object? sender, PropertyEnum.PropertyEnumEventArgs e) {
            CheckBox chkClampVitals = this.GetControl<CheckBox> ("chkClampVitals");
            if ((!chkClampVitals.IsChecked ?? false) || e.Value == null || this.Physiology == null)
                return;

            CardiacRhythms.DefaultVitals v = CardiacRhythms.Defaults (
                (CardiacRhythms.Values)Enum.Parse (typeof (CardiacRhythms.Values), e.Value));

            Physiology.HR = (int)II.Math.Clamp ((double)Physiology.VitalSignsSettings.HR, v.HRMin, v.HRMax);
            Physiology.RR = (int)II.Math.Clamp ((double)Physiology.VitalSignsSettings.RR, v.RRMin, v.RRMax);
            Physiology.SPO2 = (int)II.Math.Clamp ((double)Physiology.VitalSignsSettings.SPO2, v.SPO2Min, v.SPO2Max);
            Physiology.ETCO2 = (int)II.Math.Clamp ((double)Physiology.VitalSignsSettings.ETCO2, v.ETCO2Min, v.ETCO2Max);
            Physiology.NSBP = (int)II.Math.Clamp ((double)Physiology.VitalSignsSettings.NSBP, v.SBPMin, v.SBPMax);
            Physiology.NDBP = (int)II.Math.Clamp ((double)Physiology.VitalSignsSettings.NDBP, v.DBPMin, v.DBPMax);
            Physiology.ASBP = (int)II.Math.Clamp ((double)Physiology.VitalSignsSettings.ASBP, v.SBPMin, v.SBPMax);
            Physiology.ADBP = (int)II.Math.Clamp ((double)Physiology.VitalSignsSettings.ADBP, v.DBPMin, v.DBPMax);
            Physiology.PSP = (int)II.Math.Clamp ((double)Physiology.VitalSignsSettings.PSP, v.PSPMin, v.PSPMax);
            Physiology.PDP = (int)II.Math.Clamp ((double)Physiology.VitalSignsSettings.PDP, v.PDPMin, v.PDPMax);
            Physiology.QRSInterval = (double)II.Math.Clamp ((double)Physiology.QRSInterval, v.QRSIntervalMin, v.QRSIntervalMax);
            Physiology.QTcInterval = (double)II.Math.Clamp ((double)Physiology.QTcInterval, v.QTCIntervalMin, v.QTCIntervalMax);

            _ = UpdateView ();
        }

        private void UpdateRespiratoryRhythm (object? sender, PropertyEnum.PropertyEnumEventArgs e) {
            CheckBox chkClampVitals = this.GetControl<CheckBox> ("chkClampVitals");

            if ((!chkClampVitals.IsChecked ?? false) || e.Value == null || Physiology == null)
                return;

            Respiratory_Rhythms.Default_Vitals v = Respiratory_Rhythms.DefaultVitals (
                (Respiratory_Rhythms.Values)Enum.Parse (typeof (Respiratory_Rhythms.Values), e.Value));

            Physiology.RR = (int)II.Math.Clamp ((double)Physiology.RR, v.RRMin, v.RRMax);
            Physiology.RRIEI = (int)II.Math.Clamp ((double)Physiology.RRIEI, v.RRIEIMin, v.RRIEIMax);
            Physiology.RRIEE = (int)II.Math.Clamp ((double)Physiology.RRIEE, v.RRIEEMin, v.RRIEEMax);

            _ = UpdateView ();
        }

        private void UpdatePACatheterRhythm (object? sender, PropertyEnum.PropertyEnumEventArgs e) {
            if (e.Value == null || Physiology == null)
                return;

            PulmonaryArteryRhythms.Default_Vitals v = PulmonaryArteryRhythms.DefaultVitals (
                (PulmonaryArteryRhythms.Values)Enum.Parse (typeof (PulmonaryArteryRhythms.Values), e.Value));

            Physiology.PSP = (int)II.Math.Clamp ((double)Physiology.PSP, v.PSPMin, v.PSPMax);
            Physiology.PDP = (int)II.Math.Clamp ((double)Physiology.PDP, v.PDPMin, v.PDPMax);

            _ = UpdateView ();
        }

        public async Task UpdateView () {
            Label lblActiveStep = this.GetControl<Label> ("lblActiveStep");

            CheckBox chkClampVitals = this.GetControl<CheckBox> ("chkClampVitals");

            PropertyBP pbpNBP = this.GetControl<PropertyBP> ("pbpNBP");
            PropertyBP pbpABP = this.GetControl<PropertyBP> ("pbpABP");
            PropertyBP pbpPBP = this.GetControl<PropertyBP> ("pbpPBP");

            PropertyCheck pchkMechanicallyVentilated = this.GetControl<PropertyCheck> ("pchkMechanicallyVentilated");
            PropertyCheck pchkPulsusParadoxus = this.GetControl<PropertyCheck> ("pchkPulsusParadoxus");
            PropertyCheck pchkPulsusAlternans = this.GetControl<PropertyCheck> ("pchkPulsusAlternans");
            PropertyCheck pchkElectricalAlternans = this.GetControl<PropertyCheck> ("pchkElectricalAlternans");
            PropertyCheck pchkBifidPWave = this.GetControl<PropertyCheck> ("pchkBifidPWave");
            
            PropertyDouble pdblT = this.GetControl<PropertyDouble> ("pdblT");
            PropertyDouble pdblCO = this.GetControl<PropertyDouble> ("pdblCO");
            PropertyDouble pdblSystolicAmplitude = this.GetControl<PropertyDouble> ("pdblSystolicAmplitude");
            PropertyDouble pdblDiastolicAmplitude = this.GetControl<PropertyDouble> ("pdblDiastolicAmplitude");
            PropertyDouble pdblQRSInterval = this.GetControl<PropertyDouble> ("pdblQRSInterval");
            PropertyDouble pdblQTcInterval = this.GetControl<PropertyDouble> ("pdblQTcInterval");
            PropertyDouble pdblInspiratoryRatio = this.GetControl<PropertyDouble> ("pdblInspiratoryRatio");
            PropertyDouble pdblExpiratoryRatio = this.GetControl<PropertyDouble> ("pdblExpiratoryRatio");
            
            PropertyECGAmplitude pecgPAmplitude = this.GetControl<PropertyECGAmplitude> ("pecgPAmplitude");
            PropertyECGAmplitude pecgP2Amplitude = this.GetControl<PropertyECGAmplitude> ("pecgP2Amplitude");
            PropertyECGAmplitude pecgQAmplitude = this.GetControl<PropertyECGAmplitude> ("pecgQAmplitude");
            PropertyECGAmplitude pecgRAmplitude = this.GetControl<PropertyECGAmplitude> ("pecgRAmplitude");
            PropertyECGAmplitude pecgSAmplitude = this.GetControl<PropertyECGAmplitude> ("pecgSAmplitude");
            PropertyECGAmplitude pecgR2Amplitude = this.GetControl<PropertyECGAmplitude> ("pecgR2Amplitude");
            PropertyECGAmplitude pecgTAmplitude = this.GetControl<PropertyECGAmplitude> ("pecgTAmplitude");
            
            PropertyECGSegment pecgSTSegment = this.GetControl<PropertyECGSegment> ("pecgSTSegment");

            PropertyEnum penmCardiacRhythms = this.GetControl<PropertyEnum> ("penmCardiacRhythms");
            PropertyEnum penmRespiratoryRhythms = this.GetControl<PropertyEnum> ("penmRespiratoryRhythms");
            
            PropertyEnum penmIPPMPacingMode = this.GetControl<PropertyEnum> ("penmIPPMPacingMode");
            PropertyEnum penmIPPMSensingMode = this.GetControl<PropertyEnum> ("penmIPPMSensingMode");
            PropertyEnum penmIPPMResponseMode = this.GetControl<PropertyEnum> ("penmIPPMResponseMode");
            
            PropertyEnum penmCardiacAxis = this.GetControl<PropertyEnum> ("penmCardiacAxis");
            PropertyEnum penmPACatheterRhythm = this.GetControl<PropertyEnum> ("penmPACatheterRhythm");
            PropertyEnum penmFetalHeartRhythm = this.GetControl<PropertyEnum> ("penmFetalHeartRhythm");

            PropertyInt pintHR = this.GetControl<PropertyInt> ("pintHR");
            PropertyInt pintRR = this.GetControl<PropertyInt> ("pintRR");
            PropertyInt pintSPO2 = this.GetControl<PropertyInt> ("pintSPO2");
            PropertyInt pintETCO2 = this.GetControl<PropertyInt> ("pintETCO2");
            PropertyInt pintCVP = this.GetControl<PropertyInt> ("pintCVP");
            PropertyInt pintICP = this.GetControl<PropertyInt> ("pintICP");
            PropertyInt pintIAP = this.GetControl<PropertyInt> ("pintIAP");
            
            PropertyInt pintIPPMSetRate = this.GetControl<PropertyInt> ("pintIPPMSetRate");
            PropertyInt pintIPPMCaptureAtrial = this.GetControl<PropertyInt> ("pintIPPMCaptureAtrial");
            PropertyInt pintIPPMCaptureVentricular = this.GetControl<PropertyInt> ("pintIPPMCaptureVentricular");
            
            PropertyInt pintTCPCaptureThreshold = this.GetControl<PropertyInt> ("pintTCPCaptureThreshold");
            
            PropertyInt pintFHR = this.GetControl<PropertyInt> ("pintFHR");
            PropertyInt pintFHRVariability = this.GetControl<PropertyInt> ("pintFHRVariability");
            PropertyInt pintUCFreq = this.GetControl<PropertyInt> ("pintUCFreq");
            PropertyInt pintUCDur = this.GetControl<PropertyInt> ("pintUCDur");
            PropertyInt pintUCIntensity = this.GetControl<PropertyInt> ("pintUCIntensity");
            PropertyInt pintUCResting = this.GetControl<PropertyInt> ("pintUCResting");

            lblActiveStep.Content = String.Format ("{0}: {1}{2}",
                Instance?.Language?.Localize("SE:ActiveStep"),
                (Step is null || String.IsNullOrEmpty(Step.Name) ? "--" : Step.Name),
                (Step is null || String.IsNullOrEmpty(Step.Description)
                    ? "" : $" ({Step.Description})"));

            // Enable/Disable controls based on if Patient is null!
            chkClampVitals.IsEnabled = (Physiology != null);

            pbpNBP.IsEnabled = (Physiology != null);
            pbpABP.IsEnabled = (Physiology != null);
            pbpPBP.IsEnabled = (Physiology != null);

            pchkMechanicallyVentilated.IsEnabled = (Physiology != null);
            pchkPulsusParadoxus.IsEnabled = (Physiology != null);
            pchkPulsusAlternans.IsEnabled = (Physiology != null);
            pchkElectricalAlternans.IsEnabled = (Physiology != null);
            pchkBifidPWave.IsEnabled = (Physiology != null);

            pdblT.IsEnabled = (Physiology != null);
            pdblCO.IsEnabled = (Physiology != null);
            pdblSystolicAmplitude.IsEnabled = (Physiology != null);
            pdblDiastolicAmplitude.IsEnabled = (Physiology != null);
            pdblQRSInterval.IsEnabled = (Physiology != null);
            pdblQTcInterval.IsEnabled = (Physiology != null);
            pdblInspiratoryRatio.IsEnabled = (Physiology != null);
            pdblExpiratoryRatio.IsEnabled = (Physiology != null);

            pecgPAmplitude.IsEnabled = (Physiology != null);
            pecgP2Amplitude.IsEnabled = (Physiology != null);
            pecgQAmplitude.IsEnabled = (Physiology != null);
            pecgRAmplitude.IsEnabled = (Physiology != null);
            pecgSAmplitude.IsEnabled = (Physiology != null);
            pecgR2Amplitude.IsEnabled = (Physiology != null);
            pecgTAmplitude.IsEnabled = (Physiology != null);
            
            pecgSTSegment.IsEnabled = (Physiology != null);

            penmCardiacRhythms.IsEnabled = (Physiology != null);
            penmRespiratoryRhythms.IsEnabled = (Physiology != null);
            penmPACatheterRhythm.IsEnabled = (Physiology != null);
            
            penmIPPMPacingMode.IsEnabled = (Physiology != null);
            penmIPPMSensingMode.IsEnabled = (Physiology != null);
            penmIPPMResponseMode.IsEnabled = (Physiology != null);
            
            penmCardiacAxis.IsEnabled = (Physiology != null);
            penmFetalHeartRhythm.IsEnabled = (Physiology != null);

            pintHR.IsEnabled = (Physiology != null);
            pintRR.IsEnabled = (Physiology != null);
            pintSPO2.IsEnabled = (Physiology != null);
            pintETCO2.IsEnabled = (Physiology != null);
            pintCVP.IsEnabled = (Physiology != null);
            pintICP.IsEnabled = (Physiology != null);
            pintIAP.IsEnabled = (Physiology != null);
            
            pintIPPMSetRate.IsEnabled = (Physiology != null);
            pintIPPMCaptureAtrial.IsEnabled = (Physiology != null);
            pintIPPMCaptureVentricular.IsEnabled = (Physiology != null);

            pintTCPCaptureThreshold.IsEnabled = (Physiology != null);
            
            pintFHR.IsEnabled = (Physiology != null);
            pintFHRVariability.IsEnabled = (Physiology != null);
            pintUCFreq.IsEnabled = (Physiology != null);
            pintUCDur.IsEnabled = (Physiology != null);
            pintUCIntensity.IsEnabled = (Physiology != null);
            pintUCResting.IsEnabled = (Physiology != null);

            if (Physiology != null) {
                // Update all controls with Patient values
                await pbpNBP.Set (Physiology.VitalSignsSettings.NSBP, Physiology.VitalSignsSettings.NDBP);
                await pbpABP.Set (Physiology.VitalSignsSettings.ASBP, Physiology.VitalSignsSettings.ADBP);
                await pbpPBP.Set (Physiology.VitalSignsSettings.PSP, Physiology.VitalSignsSettings.PDP);

                await pchkMechanicallyVentilated.Set (Physiology.MechanicallyVentilated);
                await pchkPulsusParadoxus.Set (Physiology.PulsusParadoxus);
                await pchkPulsusAlternans.Set (Physiology.PulsusAlternans);
                await pchkElectricalAlternans.Set (Physiology.ElectricalAlternans);
                await pchkBifidPWave.Set (Physiology.BifidPWave);

                await pdblT.Set (Physiology.VitalSignsSettings.T);
                await pdblCO.Set (Physiology.VitalSignsSettings.CO);
                await pdblSystolicAmplitude.Set (Physiology.SystolicAmplitude ?? 1d);
                await pdblDiastolicAmplitude.Set (Physiology.DiastolicAmplitude ?? 1d);
                await pdblQRSInterval.Set (Physiology.QRSInterval);
                await pdblQTcInterval.Set (Physiology.QTcInterval);
                await pdblInspiratoryRatio.Set (Physiology.VitalSignsSettings.RRIEI);
                await pdblExpiratoryRatio.Set (Physiology.VitalSignsSettings.RRIEE);

                await pecgPAmplitude.Set (Physiology.PAmplitude);
                await pecgP2Amplitude.Set (Physiology.P2Amplitude);
                await pecgQAmplitude.Set (Physiology.QAmplitude);
                await pecgRAmplitude.Set (Physiology.RAmplitude);
                await pecgSAmplitude.Set (Physiology.SAmplitude);
                await pecgR2Amplitude.Set (Physiology.R2Amplitude);
                await pecgTAmplitude.Set (Physiology.TAmplitude);
                
                await pecgSTSegment.Set (Physiology.STElevation);

                await penmCardiacRhythms.Set ((int)Physiology.CardiacRhythm.Value);
                await penmRespiratoryRhythms.Set ((int)Physiology.RespiratoryRhythm.Value);
                await penmPACatheterRhythm.Set ((int)Physiology.PulmonaryArteryPlacement.Value);
                
                await penmIPPMPacingMode.Set ((int)Physiology.ImplantedPacemakerPacingMode.Value);
                await penmIPPMSensingMode.Set ((int)Physiology.ImplantedPacemakerSensingMode.Value);
                await penmIPPMResponseMode.Set ((int)Physiology.ImplantedPacemakerResponseMode.Value);
                
                await penmCardiacAxis.Set ((int)Physiology.CardiacAxis.Value);
                await penmFetalHeartRhythm.Set ((int)Physiology.ObstetricFetalHeartRhythm.Value);

                await pintHR.Set (Physiology.VitalSignsSettings.HR);
                await pintRR.Set (Physiology.VitalSignsSettings.RR);
                await pintSPO2.Set (Physiology.VitalSignsSettings.SPO2);
                await pintETCO2.Set (Physiology.VitalSignsSettings.ETCO2);
                await pintCVP.Set (Physiology.VitalSignsSettings.CVP);
                await pintICP.Set (Physiology.VitalSignsSettings.ICP);
                await pintIAP.Set (Physiology.VitalSignsSettings.IAP);
                
                await pintIPPMSetRate.Set (Physiology.ImplantedPacemakerSetRate);
                await pintIPPMCaptureAtrial.Set (Physiology.ImplantedPacemakerCaptureAtrial);
                await pintIPPMCaptureVentricular.Set (Physiology.ImplantedPacemakerCaptureVentricular);
                
                await pintTCPCaptureThreshold.Set (Physiology.TranscutaneousPacemakerCaptureThreshold);
                
                await pintFHR.Set (Physiology.VitalSignsSettings.FetalHR);
                await pintFHRVariability.Set (Physiology.ObstetricFetalRateVariability);
                await pintUCFreq.Set (Physiology.ObstetricContractionFrequency);
                await pintUCDur.Set (Physiology.ObstetricContractionDuration);
                await pintUCIntensity.Set (Physiology.ObstetricContractionIntensity);
                await pintUCResting.Set (Physiology.ObstetricUterineRestingTone);
            }
        }

        /* Generic Menu Items (across all Panels) */

        private void MenuFileNew_Click (object sender, RoutedEventArgs e)
            => Instance?.WindowScenarioEditor?.MenuFileNew_Click (sender, e);

        private void MenuFileLoad_Click (object sender, RoutedEventArgs e)
            => Instance?.WindowScenarioEditor?.MenuFileLoad_Click (sender, e);

        private void MenuFileSave_Click (object sender, RoutedEventArgs e)
            => Instance?.WindowScenarioEditor?.MenuFileSave_Click (sender, e);

        private void MenuFileSaveAs_Click (object sender, RoutedEventArgs e)
            => Instance?.WindowScenarioEditor?.MenuFileSaveAs_Click (sender, e);

        private void MenuFileExit_Click (object sender, RoutedEventArgs e)
            => Instance?.WindowScenarioEditor?.MenuFileExit_Click (sender, e);
        
        private void MenuSetTheme_Click (object sender, RoutedEventArgs e) {
            II.Settings.Instance.Themes theme = sender switch {
                MenuItem { Name: "menuThemeLight" } => II.Settings.Instance.Themes.Light,
                MenuItem { Name: "menuThemeDark" } => II.Settings.Instance.Themes.Dark,
                _ => II.Settings.Instance.Themes.System
            };

            if (Instance is null) return;

            Instance.Settings.Theme = theme;
            Instance.Settings.Save ();
            UpdateThemeMenuChecks ();
            Instance.ApplyThemeVariant (theme);
        }

        private void UpdateThemeMenuChecks () {
            if (Instance is null) return;

            this.GetControl<MenuItem> ("menuThemeSystem").IsChecked = Instance.Settings.Theme == II.Settings.Instance.Themes.System;
            this.GetControl<MenuItem> ("menuThemeLight").IsChecked = Instance.Settings.Theme == II.Settings.Instance.Themes.Light;
            this.GetControl<MenuItem> ("menuThemeDark").IsChecked = Instance.Settings.Theme == II.Settings.Instance.Themes.Dark;
        }
    }
}