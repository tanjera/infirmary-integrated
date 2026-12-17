using Microsoft.VisualStudio.TestTools.UnitTesting;

using System;
using System.Collections.Generic;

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
            ICP = 25,
            IAP = 15,
            RRIEI = 1.1d,
            RRIEE = 2.2d
        };

        /* Default Patient parameters */
        private static DateTime Updated = DateTime.Now;

        /* Basic vital signs and advanced hemodynamics (partial) */
        private static CardiacRhythms.Values Cardiac_Rhythm = CardiacRhythms.Values.Atrial_Fibrillation;
        private static Respiratory_Rhythms.Values Respiratory_Rhythm = Respiratory_Rhythms.Values.Apnea;
        private static PulmonaryArteryRhythms.Values PulmonaryArtery_Placement = PulmonaryArteryRhythms.Values.Pulmonary_Capillary_Wedge;

        /* Respiratory profile (partial) */
        private static bool Mechanically_Ventilated = true;
        private static bool Respiration_Inflated = true;

        /* Cardiac profile */
        private static int Pacemaker_Threshold = 75;
        private static bool Pulsus_Paradoxus = true;
        private static bool _pulsusAlternans = true;
        private static Cardiac_Axes.Values Cardiac_Axis = Cardiac_Axes.Values.Indeterminate;
        private static double [] ST_Elevation = new double [] { 0.1d, 0.1d, 0.1d, 0.1d, 0.1d, 0.1d, 0.1d, 0.1d, 0.1d, 0.1d, 0.1d, 0.1d };
        private static double [] T_Elevation = new double [] { 0.1d, 0.1d, 0.1d, 0.1d, 0.1d, 0.1d, 0.1d, 0.1d, 0.1d, 0.1d, 0.1d, 0.1d };

        /* Obstetric profile */
        private static Scales.Intensity.Values UC_Intensity = Scales.Intensity.Values.Mild;
        private static Scales.Intensity.Values FHR_Variability = Scales.Intensity.Values.Moderate;
        private static int UC_Frequency = 64;
        private static int UC_Duration = 32;
        private static int FHR = 142;

        private static List<FetalHeart_Rhythms.Values> FHR_Decelerations = new List<FetalHeart_Rhythms.Values> () {
            FetalHeart_Rhythms.Values.Acceleration,
            FetalHeart_Rhythms.Values.DecelerationVariable
        };

        /* General Device Settings */
        private static bool TransducerZeroed_CVP = true;
        private static bool TransducerZeroed_ABP = true;
        private static bool TransducerZeroed_PA = true;
        private static bool TransducerZeroed_ICP = true;
        private static bool TransducerZeroed_IAP = true;

        /* Defibrillator parameters */
        private static int Pacemaker_Rate = 66;
        private static int Pacemaker_Energy = 37;

        /* Intra-aortic balloon pump parameters */
        private static int IABP_AP = 100;
        private static int IABP_DBP = 50;
        private static int IABP_MAP = 80;
        private static bool IABP_Active = true;
        private static string IABP_Trigger = "Semi-Auto";

        [TestMethod]
        public void SaveLoad_Consistency () {
            II.Patient p1 = new II.Patient ();

            p1.VitalSignsSettings.Set (Default_VS);
            p1.VitalSignsActual.Set (Default_VS);

            II.Patient p2 = new II.Patient ();
            p2.Load_Process (p1.Save ());

            // File metadata
            Assert.AreEqual (II.Utility.DateTime_ToString (p1.Updated), II.Utility.DateTime_ToString (p2.Updated));

            // Compare vital sign settings
            Assert.AreEqual (p1.VitalSignsSettings.HR, p2.VitalSignsSettings.HR);
            Assert.AreEqual (p1.VitalSignsSettings.NSBP, p2.VitalSignsSettings.NSBP);
            Assert.AreEqual (p1.VitalSignsSettings.NDBP, p2.VitalSignsSettings.NDBP);
            Assert.AreEqual (p1.VitalSignsSettings.NMAP, p2.VitalSignsSettings.NMAP);
            Assert.AreEqual (p1.VitalSignsSettings.RR, p2.VitalSignsSettings.RR);
            Assert.AreEqual (p1.VitalSignsSettings.SPO2, p2.VitalSignsSettings.SPO2);
            Assert.AreEqual (p1.VitalSignsSettings.T, p2.VitalSignsSettings.T);
            Assert.AreEqual (p1.VitalSignsSettings.ETCO2, p2.VitalSignsSettings.ETCO2);
            Assert.AreEqual (p1.VitalSignsSettings.CVP, p2.VitalSignsSettings.CVP);
            Assert.AreEqual (p1.VitalSignsSettings.ASBP, p2.VitalSignsSettings.ASBP);
            Assert.AreEqual (p1.VitalSignsSettings.ADBP, p2.VitalSignsSettings.ADBP);
            Assert.AreEqual (p1.VitalSignsSettings.AMAP, p2.VitalSignsSettings.AMAP);
            Assert.AreEqual (p1.VitalSignsSettings.PSP, p2.VitalSignsSettings.PSP);
            Assert.AreEqual (p1.VitalSignsSettings.PDP, p2.VitalSignsSettings.PDP);
            Assert.AreEqual (p1.VitalSignsSettings.PMP, p2.VitalSignsSettings.PMP);
            Assert.AreEqual (p1.VitalSignsSettings.CO, p2.VitalSignsSettings.CO);
            Assert.AreEqual (p1.VitalSignsSettings.ICP, p2.VitalSignsSettings.ICP);
            Assert.AreEqual (p1.VitalSignsSettings.IAP, p2.VitalSignsSettings.IAP);
            Assert.AreEqual (p1.VitalSignsSettings.RRIEI, p2.VitalSignsSettings.RRIEI);
            Assert.AreEqual (p1.VitalSignsSettings.RRIEE, p2.VitalSignsSettings.RRIEE);

            // Compare actual vital signs
            Assert.AreEqual (p1.VitalSignsActual.HR, p2.VitalSignsActual.HR);
            Assert.AreEqual (p1.VitalSignsActual.NSBP, p2.VitalSignsActual.NSBP);
            Assert.AreEqual (p1.VitalSignsActual.NDBP, p2.VitalSignsActual.NDBP);
            Assert.AreEqual (p1.VitalSignsActual.NMAP, p2.VitalSignsActual.NMAP);
            Assert.AreEqual (p1.VitalSignsActual.RR, p2.VitalSignsActual.RR);
            Assert.AreEqual (p1.VitalSignsActual.SPO2, p2.VitalSignsActual.SPO2);
            Assert.AreEqual (p1.VitalSignsActual.T, p2.VitalSignsActual.T);
            Assert.AreEqual (p1.VitalSignsActual.ETCO2, p2.VitalSignsActual.ETCO2);
            Assert.AreEqual (p1.VitalSignsActual.CVP, p2.VitalSignsActual.CVP);
            Assert.AreEqual (p1.VitalSignsActual.ASBP, p2.VitalSignsActual.ASBP);
            Assert.AreEqual (p1.VitalSignsActual.ADBP, p2.VitalSignsActual.ADBP);
            Assert.AreEqual (p1.VitalSignsActual.AMAP, p2.VitalSignsActual.AMAP);
            Assert.AreEqual (p1.VitalSignsActual.PSP, p2.VitalSignsActual.PSP);
            Assert.AreEqual (p1.VitalSignsActual.PDP, p2.VitalSignsActual.PDP);
            Assert.AreEqual (p1.VitalSignsActual.PMP, p2.VitalSignsActual.PMP);
            Assert.AreEqual (p1.VitalSignsActual.CO, p2.VitalSignsActual.CO);
            Assert.AreEqual (p1.VitalSignsActual.ICP, p2.VitalSignsActual.ICP);
            Assert.AreEqual (p1.VitalSignsActual.IAP, p2.VitalSignsActual.IAP);
            Assert.AreEqual (p1.VitalSignsActual.RRIEI, p2.VitalSignsActual.RRIEI);
            Assert.AreEqual (p1.VitalSignsActual.RRIEE, p2.VitalSignsActual.RRIEE);

            // Compare additional fields
            Assert.AreEqual (p1.Cardiac_Rhythm.Value, p2.Cardiac_Rhythm.Value);
            Assert.AreEqual (p1.Respiratory_Rhythm.Value, p2.Respiratory_Rhythm.Value);
            Assert.AreEqual (p1.PulmonaryArtery_Placement.Value, p2.PulmonaryArtery_Placement.Value);

            // Advanced respiratory profile
            Assert.AreEqual (p1.Mechanically_Ventilated, p2.Mechanically_Ventilated);
            Assert.AreEqual (p1.Respiration_Inflated, p2.Respiration_Inflated);

            // Advanced cardiac profile
            Assert.AreEqual (p1.Pacemaker_Threshold, p2.Pacemaker_Threshold);
            Assert.AreEqual (p1.Pulsus_Paradoxus, p2.Pulsus_Paradoxus);
            Assert.AreEqual (p1.Pulsus_Alternans, p2.Pulsus_Alternans);
            Assert.AreEqual (p1.Cardiac_Axis.Value, p2.Cardiac_Axis.Value);

            Assert.AreEqual (p1.ST_Elevation.Length, p2.ST_Elevation.Length);
            for (int i = 0; i < p1.ST_Elevation.Length; i++)
                Assert.AreEqual (p1.ST_Elevation [i], p2.ST_Elevation [i]);

            Assert.AreEqual (p1.T_Elevation.Length, p2.T_Elevation.Length);
            for (int i = 0; i < p1.T_Elevation.Length; i++)
                Assert.AreEqual (p1.T_Elevation [i], p2.T_Elevation [i]);

            // Obstetric profile
            Assert.AreEqual (p1.Contraction_Intensity.Value, p2.Contraction_Intensity.Value);
            Assert.AreEqual (p1.FHR_Variability.Value, p2.FHR_Variability.Value);
            Assert.AreEqual (p1.Contraction_Frequency, p2.Contraction_Frequency);
            Assert.AreEqual (p1.Contraction_Duration, p2.Contraction_Duration);
            Assert.AreEqual (p1.FHR, p2.FHR);

            Assert.AreEqual (p1.FHR_AccelDecels.ValueList.Count, p2.FHR_AccelDecels.ValueList.Count);
            for (int i = 0; i < p1.FHR_AccelDecels.ValueList.Count; i++)
                Assert.AreEqual (p1.FHR_AccelDecels.ValueList [i], p2.FHR_AccelDecels.ValueList [i]);

            Assert.AreEqual (p1.Uterus_Contracted, p2.Uterus_Contracted);

            // General device settings
            Assert.AreEqual (p1.TransducerZeroed_CVP, p2.TransducerZeroed_CVP);
            Assert.AreEqual (p1.TransducerZeroed_ABP, p2.TransducerZeroed_ABP);
            Assert.AreEqual (p1.TransducerZeroed_PA, p2.TransducerZeroed_PA);
            Assert.AreEqual (p1.TransducerZeroed_ICP, p2.TransducerZeroed_ICP);
            Assert.AreEqual (p1.TransducerZeroed_IAP, p2.TransducerZeroed_IAP);

            // Defibrillator parameters
            Assert.AreEqual (p1.Pacemaker_Rate, p2.Pacemaker_Rate);
            Assert.AreEqual (p1.Pacemaker_Energy, p2.Pacemaker_Energy);

            // Intra-aortic balloon pump parameters
            Assert.AreEqual (p1.IABP_AP, p2.IABP_AP);
            Assert.AreEqual (p1.IABP_DBP, p2.IABP_DBP);
            Assert.AreEqual (p1.IABP_MAP, p2.IABP_MAP);
            Assert.AreEqual (p1.IABP_Active, p2.IABP_Active);
            Assert.AreEqual (p1.IABP_Trigger, p2.IABP_Trigger);
        }

        [TestMethod]
        public void VitalSigns_Set () {
            II.Patient p = new II.Patient ();

            p.VitalSignsSettings.Set (Default_VS);
            p.VitalSignsActual.Set (Default_VS);

            Assert.AreEqual (Default_VS.HR, p.VitalSignsSettings.HR);
            Assert.AreEqual (Default_VS.NSBP, p.VitalSignsSettings.NSBP);
            Assert.AreEqual (Default_VS.NDBP, p.VitalSignsSettings.NDBP);
            Assert.AreEqual (Default_VS.NMAP, p.VitalSignsSettings.NMAP);
            Assert.AreEqual (Default_VS.RR, p.VitalSignsSettings.RR);
            Assert.AreEqual (Default_VS.T, p.VitalSignsSettings.T);
            Assert.AreEqual (Default_VS.ETCO2, p.VitalSignsSettings.ETCO2);
            Assert.AreEqual (Default_VS.CVP, p.VitalSignsSettings.CVP);
            Assert.AreEqual (Default_VS.ASBP, p.VitalSignsSettings.ASBP);
            Assert.AreEqual (Default_VS.ADBP, p.VitalSignsSettings.ADBP);
            Assert.AreEqual (Default_VS.AMAP, p.VitalSignsSettings.AMAP);
            Assert.AreEqual (Default_VS.PSP, p.VitalSignsSettings.PSP);
            Assert.AreEqual (Default_VS.PDP, p.VitalSignsSettings.PDP);
            Assert.AreEqual (Default_VS.PMP, p.VitalSignsSettings.PMP);
            Assert.AreEqual (Default_VS.PDP, p.VitalSignsSettings.PDP);
            Assert.AreEqual (Default_VS.ICP, p.VitalSignsSettings.ICP);
            Assert.AreEqual (Default_VS.IAP, p.VitalSignsSettings.IAP);
            Assert.AreEqual (Default_VS.RRIEI, p.VitalSignsSettings.RRIEI);
            Assert.AreEqual (Default_VS.RRIEE, p.VitalSignsSettings.RRIEE);

            Assert.AreEqual (Default_VS.HR, p.VitalSignsActual.HR);
            Assert.AreEqual (Default_VS.NSBP, p.VitalSignsActual.NSBP);
            Assert.AreEqual (Default_VS.NDBP, p.VitalSignsActual.NDBP);
            Assert.AreEqual (Default_VS.NMAP, p.VitalSignsActual.NMAP);
            Assert.AreEqual (Default_VS.RR, p.VitalSignsActual.RR);
            Assert.AreEqual (Default_VS.T, p.VitalSignsActual.T);
            Assert.AreEqual (Default_VS.ETCO2, p.VitalSignsActual.ETCO2);
            Assert.AreEqual (Default_VS.CVP, p.VitalSignsActual.CVP);
            Assert.AreEqual (Default_VS.ASBP, p.VitalSignsActual.ASBP);
            Assert.AreEqual (Default_VS.ADBP, p.VitalSignsActual.ADBP);
            Assert.AreEqual (Default_VS.AMAP, p.VitalSignsActual.AMAP);
            Assert.AreEqual (Default_VS.PSP, p.VitalSignsActual.PSP);
            Assert.AreEqual (Default_VS.PDP, p.VitalSignsActual.PDP);
            Assert.AreEqual (Default_VS.PMP, p.VitalSignsActual.PMP);
            Assert.AreEqual (Default_VS.PDP, p.VitalSignsActual.PDP);
            Assert.AreEqual (Default_VS.ICP, p.VitalSignsActual.ICP);
            Assert.AreEqual (Default_VS.IAP, p.VitalSignsActual.IAP);
            Assert.AreEqual (Default_VS.RRIEI, p.VitalSignsActual.RRIEI);
            Assert.AreEqual (Default_VS.RRIEE, p.VitalSignsActual.RRIEE);
        }

        [TestMethod]
        public void UpdateParameters () {
            II.Patient p = new II.Patient ();

            p.UpdateParameters (Default_VS.HR,
                Default_VS.NSBP, Default_VS.NDBP, Default_VS.NMAP,
                Default_VS.RR,
                Default_VS.SPO2,
                Default_VS.T,
                Cardiac_Rhythm, Respiratory_Rhythm,
                Default_VS.ETCO2,
                Default_VS.CVP,
                Default_VS.ASBP, Default_VS.ADBP, Default_VS.AMAP,
                Default_VS.CO,
                PulmonaryArtery_Placement,
                Default_VS.PSP, Default_VS.PDP, Default_VS.PMP,
                Default_VS.ICP,
                Default_VS.IAP,
                Mechanically_Ventilated,
                Default_VS.RRIEI, Default_VS.RRIEE,
                Pacemaker_Threshold,
                Pulsus_Paradoxus, _pulsusAlternans,
                Cardiac_Axis,
                ST_Elevation, T_Elevation,
                FHR,
                FHR_Variability, FHR_Decelerations,
                UC_Frequency, UC_Duration, UC_Intensity);

            Assert.AreEqual (Default_VS.HR, p.VitalSignsSettings.HR);
            Assert.AreEqual (Default_VS.NSBP, p.VitalSignsSettings.NSBP);
            Assert.AreEqual (Default_VS.NDBP, p.VitalSignsSettings.NDBP);
            Assert.AreEqual (Default_VS.NMAP, p.VitalSignsSettings.NMAP);
            Assert.AreEqual (Default_VS.RR, p.VitalSignsSettings.RR);
            Assert.AreEqual (Default_VS.SPO2, p.VitalSignsSettings.SPO2);
            Assert.AreEqual (Default_VS.T, p.VitalSignsSettings.T);
            Assert.AreEqual (Cardiac_Rhythm, p.Cardiac_Rhythm.Value);
            Assert.AreEqual (Respiratory_Rhythm, p.Respiratory_Rhythm.Value);
            Assert.AreEqual (Default_VS.ETCO2, p.VitalSignsSettings.ETCO2);
            Assert.AreEqual (Default_VS.CVP, p.VitalSignsSettings.CVP);
            Assert.AreEqual (Default_VS.ASBP, p.VitalSignsSettings.ASBP);
            Assert.AreEqual (Default_VS.ADBP, p.VitalSignsSettings.ADBP);
            Assert.AreEqual (Default_VS.AMAP, p.VitalSignsSettings.AMAP);
            Assert.AreEqual (PulmonaryArtery_Placement, p.PulmonaryArtery_Placement.Value);
            Assert.AreEqual (Default_VS.PSP, p.VitalSignsSettings.PSP);
            Assert.AreEqual (Default_VS.PDP, p.VitalSignsSettings.PDP);
            Assert.AreEqual (Default_VS.PMP, p.VitalSignsSettings.PMP);
            Assert.AreEqual (Default_VS.ICP, p.VitalSignsSettings.ICP);
            Assert.AreEqual (Default_VS.IAP, p.VitalSignsSettings.IAP);
            Assert.AreEqual (Mechanically_Ventilated, p.Mechanically_Ventilated);
            Assert.AreEqual (Default_VS.RRIEI, p.VitalSignsSettings.RRIEI);
            Assert.AreEqual (Default_VS.RRIEE, p.VitalSignsSettings.RRIEE);
            Assert.AreEqual (Pacemaker_Threshold, p.Pacemaker_Threshold);
            Assert.AreEqual (Pulsus_Paradoxus, p.Pulsus_Paradoxus);
            Assert.AreEqual (_pulsusAlternans, p.Pulsus_Alternans);
            Assert.AreEqual (Cardiac_Axis, p.Cardiac_Axis.Value);
            Assert.AreEqual (ST_Elevation, p.ST_Elevation);
            Assert.AreEqual (T_Elevation, p.T_Elevation);
            Assert.AreEqual (FHR, p.FHR);
            Assert.AreEqual (FHR_Variability, p.FHR_Variability.Value);
            Assert.AreEqual (FHR_Decelerations, p.FHR_AccelDecels.ValueList);
            Assert.AreEqual (UC_Frequency, p.Contraction_Frequency);
            Assert.AreEqual (UC_Duration, p.Contraction_Duration);
            Assert.AreEqual (UC_Intensity, p.Contraction_Intensity.Value);
        }
    }
}