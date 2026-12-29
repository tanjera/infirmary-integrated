using Microsoft.VisualStudio.TestTools.UnitTesting;

using System;
using System.Threading.Tasks;

using II;

namespace Tests {

    [TestClass]
    public class Patient {
        /* Default Vital Sign parameters */

        private II.Physiology.VitalSigns Default_VS = new II.Physiology.VitalSigns () {
            HR = 100,
            NSBP = 200,
            NDBP = 100,
            NMAP = 150,
            RR = 40,
            SPO2 = 80,
            T = 38.9d,
            ETCO2 = 25,
            CVP = 14,
            ASBP = 200,
            ADBP = 100,
            AMAP = 150,
            PSP = 45,
            PDP = 30,
            PMP = 37,
            CO = 4.5d,
            ICP = 25,
            IAP = 15,
            RRIEI = 1.1d,
            RRIEE = 2.2d,
            FetalHR = 142
        };

        private static readonly double [] ST_Elevation = { 0.1d, 0.2d, 0.3d, 0.4d, 0.5d, 0.6d, 0.7d, 0.8d, 0.9d, 1.0d, 1.1d, 1.2d };
        private static readonly double [] T_Amplitude = { 1.1d, 1.2d, 1.3d, 1.4d, 1.5d, 1.6d, 1.7d, 1.8d, 1.9d, 2.0d, 2.1d, 2.2d };

        [TestMethod]
        public async Task SaveLoad_Consistency () {
            II.Physiology p1 = new (null);
            II.Physiology p2 = new (null);

            try {
                await SetParameters (p1);
                p1.Updated = new DateTime (2024, 3, 5, 12, 34, 56, DateTimeKind.Utc);
                p1.TranscutaneousPacemakerRate = 66;
                p1.TranscutaneousPacemakerEnergy = 37;
                p1.IABPAP = 100;
                p1.IABPDBP = 50;
                p1.IABPMAP = 80;
                p1.IABPActive = true;
                p1.IABPTrigger = II.Physiology.IABPTriggers.Pressure;
                p1.VitalSignsActual.HR = 17;

                await p2.Load (p1.Save ());

                Assert.AreEqual (II.Utility.DateTime_ToString (p1.Updated), II.Utility.DateTime_ToString (p2.Updated));
                AssertVitalSigns (Default_VS, p2.VitalSignsSettings);
                AssertVitalSigns (Default_VS, p2.VitalSignsActual);
                AssertParameters (p2);
                Assert.AreEqual (p1.TranscutaneousPacemakerRate, p2.TranscutaneousPacemakerRate);
                Assert.AreEqual (p1.TranscutaneousPacemakerEnergy, p2.TranscutaneousPacemakerEnergy);
                Assert.AreEqual (p1.IABPAP, p2.IABPAP);
                Assert.AreEqual (p1.IABPDBP, p2.IABPDBP);
                Assert.AreEqual (p1.IABPMAP, p2.IABPMAP);
                Assert.AreEqual (p1.IABPActive, p2.IABPActive);
                Assert.AreEqual (p1.IABPTrigger, p2.IABPTrigger);
            } finally {
                p1.Dispose ();
                p2.Dispose ();
            }
        }

        [TestMethod]
        public async Task VitalSigns_Set () {
            II.Physiology p = new (null);

            try {
                await p.VitalSignsSettings.Set (Default_VS);
                await p.VitalSignsActual.Set (Default_VS);

                AssertVitalSigns (Default_VS, p.VitalSignsSettings);
                AssertVitalSigns (Default_VS, p.VitalSignsActual);
                p.VitalSignsSettings.HR = 123;
                Assert.AreEqual (100, Default_VS.HR);
                Assert.AreEqual (100, p.VitalSignsActual.HR);
            } finally {
                p.Dispose ();
            }
        }

        [TestMethod]
        public async Task UpdateParameters () {
            II.Physiology p = new (null);

            try {
                p.Updated = DateTime.MinValue;
                await SetParameters (p);

                AssertVitalSigns (Default_VS, p.VitalSignsSettings);
                AssertVitalSigns (Default_VS, p.VitalSignsActual);
                AssertParameters (p);
                Assert.AreNotEqual (DateTime.MinValue, p.Updated);
            } finally {
                p.Dispose ();
            }
        }

        private async Task SetParameters (II.Physiology p) {
            p.VitalSignsActual.HR = 17;
            await p.UpdateParameters_Cardiac (
                Default_VS.HR, Default_VS.NSBP, Default_VS.NDBP, Default_VS.NMAP,
                Default_VS.SPO2, Default_VS.T, CardiacRhythms.Values.AtrialFlutter,
                Default_VS.CVP, Default_VS.ASBP, Default_VS.ADBP, Default_VS.AMAP,
                Default_VS.CO, PulmonaryArteryRhythms.Values.PulmonaryCapillaryWedge,
                Default_VS.PSP, Default_VS.PDP, Default_VS.PMP, Default_VS.ICP, Default_VS.IAP,
                1.2d, 0.8d,
                ImplantedPacemakerModes.Values.Off, ImplantedPacemakerModes.Values.Off,
                ImplantedPacemakerResponseModes.Values.Off, 60, 0, 0,
                75, true, true, true, true, Cardiac_Axes.Values.Indeterminate,
                0.12d, 0.46d, null, null, null, null, null, null, T_Amplitude, ST_Elevation);
            Assert.AreEqual (Default_VS.HR, p.VitalSignsActual.HR);

            p.VitalSignsActual.RR = 17;
            await p.UpdateParameters_Respiratory (Default_VS.RR, Respiratory_Rhythms.Values.Apnea,
                Default_VS.ETCO2, true, Default_VS.RRIEI, Default_VS.RRIEE);
            Assert.AreEqual (Default_VS.RR, p.VitalSignsActual.RR);

            p.VitalSignsActual.FetalHR = 17;
            await p.UpdateParameters_Obstetric (Default_VS.FetalHR, 12, FetalHeart_Rhythms.Values.DecelerationVariable,
                64, 32, 45, 8);
            Assert.AreEqual (Default_VS.FetalHR, p.VitalSignsActual.FetalHR);
        }

        private static void AssertParameters (II.Physiology p) {
            Assert.AreEqual (CardiacRhythms.Values.AtrialFlutter, p.CardiacRhythm.Value);
            Assert.AreEqual (Respiratory_Rhythms.Values.Apnea, p.RespiratoryRhythm.Value);
            Assert.AreEqual (PulmonaryArteryRhythms.Values.PulmonaryCapillaryWedge, p.PulmonaryArteryPlacement.Value);
            Assert.AreEqual (1.2d, p.SystolicAmplitude);
            Assert.AreEqual (0.8d, p.DiastolicAmplitude);
            Assert.IsTrue (p.MechanicallyVentilated);
            Assert.AreEqual (75, p.TranscutaneousPacemakerCaptureThreshold);
            Assert.IsTrue (p.PulsusParadoxus);
            Assert.IsTrue (p.PulsusAlternans);
            Assert.IsTrue (p.ElectricalAlternans);
            Assert.IsTrue (p.BifidPWave);
            Assert.AreEqual (Cardiac_Axes.Values.Indeterminate, p.CardiacAxis.Value);
            Assert.AreEqual (0.12d, p.QRSInterval);
            Assert.AreEqual (0.46d, p.QTcInterval);
            CollectionAssert.AreEqual (ST_Elevation, p.STElevation);
            CollectionAssert.AreEqual (T_Amplitude, p.TAmplitude);
            Assert.AreEqual (12, p.ObstetricFetalRateVariability);
            Assert.AreEqual (FetalHeart_Rhythms.Values.DecelerationVariable, p.ObstetricFetalHeartRhythm.Value);
            Assert.AreEqual (64, p.ObstetricContractionFrequency);
            Assert.AreEqual (32, p.ObstetricContractionDuration);
            Assert.AreEqual (45, p.ObstetricContractionIntensity);
            Assert.AreEqual (8, p.ObstetricUterineRestingTone);
        }

        private static void AssertVitalSigns (II.Physiology.VitalSigns expected, II.Physiology.VitalSigns actual) {
            Assert.AreEqual (expected.HR, actual.HR);
            Assert.AreEqual (expected.NSBP, actual.NSBP);
            Assert.AreEqual (expected.NDBP, actual.NDBP);
            Assert.AreEqual (expected.NMAP, actual.NMAP);
            Assert.AreEqual (expected.RR, actual.RR);
            Assert.AreEqual (expected.SPO2, actual.SPO2);
            Assert.AreEqual (expected.T, actual.T);
            Assert.AreEqual (expected.ETCO2, actual.ETCO2);
            Assert.AreEqual (expected.CVP, actual.CVP);
            Assert.AreEqual (expected.ASBP, actual.ASBP);
            Assert.AreEqual (expected.ADBP, actual.ADBP);
            Assert.AreEqual (expected.AMAP, actual.AMAP);
            Assert.AreEqual (expected.PSP, actual.PSP);
            Assert.AreEqual (expected.PDP, actual.PDP);
            Assert.AreEqual (expected.PMP, actual.PMP);
            Assert.AreEqual (expected.CO, actual.CO);
            Assert.AreEqual (expected.ICP, actual.ICP);
            Assert.AreEqual (expected.IAP, actual.IAP);
            Assert.AreEqual (expected.RRIEI, actual.RRIEI);
            Assert.AreEqual (expected.RRIEE, actual.RRIEE);
            Assert.AreEqual (expected.FetalHR, actual.FetalHR);
        }
    }
}