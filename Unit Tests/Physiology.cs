using Microsoft.VisualStudio.TestTools.UnitTesting;

using System;
using System.Globalization;
using System.Linq;

using II;

namespace Tests {

    [TestClass]
    public class PhysiologyTests {

        const int AmplitudeLength = 12;
        const int ElevationLength = 12;

        [TestMethod]
        public async System.Threading.Tasks.Task SaveLoad_UsesInvariantCultureForAmplitudeArrays () {
            CultureInfo originalCulture = CultureInfo.CurrentCulture;
            Physiology source = new (null);
            Physiology loaded = new (null);

            try {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo ("fr-FR");

                source.PAmplitude = CreateAmplitude (0.25d);
                source.P2Amplitude = CreateAmplitude (1.25d);
                source.QAmplitude = CreateAmplitude (2.25d);
                source.RAmplitude = CreateAmplitude (3.25d);
                source.SAmplitude = CreateAmplitude (4.25d);
                source.R2Amplitude = CreateAmplitude (5.25d);
                source.TAmplitude = CreateAmplitude (6.25d);
                source.STElevation = CreateElevation(8.25d);

                string saved = source.Save ();

                Assert.AreEqual (InvariantValues (source.PAmplitude), GetFieldValue (saved, "P_Amplitude"));
                Assert.AreEqual (InvariantValues (source.P2Amplitude), GetFieldValue (saved, "P2_Amplitude"));
                Assert.AreEqual (InvariantValues (source.QAmplitude), GetFieldValue (saved, "Q_Amplitude"));
                Assert.AreEqual (InvariantValues (source.RAmplitude), GetFieldValue (saved, "R_Amplitude"));
                Assert.AreEqual (InvariantValues (source.SAmplitude), GetFieldValue (saved, "S_Amplitude"));
                Assert.AreEqual (InvariantValues (source.R2Amplitude), GetFieldValue (saved, "R2_Amplitude"));
                Assert.AreEqual (InvariantValues (source.TAmplitude), GetFieldValue (saved, "T_Amplitude"));
                Assert.AreEqual (InvariantValues (source.STElevation), GetFieldValue (saved, "ST_Elevation"));

                loaded.PAmplitude = new double [AmplitudeLength];
                loaded.P2Amplitude = new double [AmplitudeLength];
                loaded.QAmplitude = new double [AmplitudeLength];
                loaded.RAmplitude = new double [AmplitudeLength];
                loaded.SAmplitude = new double [AmplitudeLength];
                loaded.R2Amplitude = new double [AmplitudeLength];
                loaded.TAmplitude = new double [AmplitudeLength];
                loaded.STElevation = new double [ElevationLength];

                await loaded.Load (saved);

                CollectionAssert.AreEqual (source.PAmplitude, loaded.PAmplitude);
                CollectionAssert.AreEqual (source.P2Amplitude, loaded.P2Amplitude);
                CollectionAssert.AreEqual (source.QAmplitude, loaded.QAmplitude);
                CollectionAssert.AreEqual (source.RAmplitude, loaded.RAmplitude);
                CollectionAssert.AreEqual (source.SAmplitude, loaded.SAmplitude);
                CollectionAssert.AreEqual (source.R2Amplitude, loaded.R2Amplitude);
                CollectionAssert.AreEqual (source.TAmplitude, loaded.TAmplitude);
                CollectionAssert.AreEqual (source.STElevation, loaded.STElevation);
            } finally {
                loaded.Dispose ();
                source.Dispose ();
                CultureInfo.CurrentCulture = originalCulture;
            }
        }

        [TestMethod]
        public void Save_OmitsNullAmplitudeArraysAndWritesEmptyArrays () {
            Physiology physiology = new (null);

            try {
                physiology.PAmplitude = null;
                physiology.P2Amplitude = null;
                physiology.QAmplitude = null;
                physiology.RAmplitude = null;
                physiology.SAmplitude = null;
                physiology.R2Amplitude = null;
                physiology.TAmplitude = null;
                physiology.STElevation = null;

                string nullArraysSaved = physiology.Save ();

                Assert.IsNull (GetFieldValue (nullArraysSaved, "P_Amplitude"));
                Assert.IsNull (GetFieldValue (nullArraysSaved, "P2_Amplitude"));
                Assert.IsNull (GetFieldValue (nullArraysSaved, "Q_Amplitude"));
                Assert.IsNull (GetFieldValue (nullArraysSaved, "R_Amplitude"));
                Assert.IsNull (GetFieldValue (nullArraysSaved, "S_Amplitude"));
                Assert.IsNull (GetFieldValue (nullArraysSaved, "R2_Amplitude"));
                Assert.IsNull (GetFieldValue (nullArraysSaved, "T_Amplitude"));
                Assert.IsNull (GetFieldValue (nullArraysSaved, "ST_Elevation"));

                physiology.PAmplitude = Array.Empty<double> ();
                physiology.P2Amplitude = Array.Empty<double> ();
                physiology.QAmplitude = Array.Empty<double> ();
                physiology.RAmplitude = Array.Empty<double> ();
                physiology.SAmplitude = Array.Empty<double> ();
                physiology.R2Amplitude = Array.Empty<double> ();
                physiology.TAmplitude = Array.Empty<double> ();
                physiology.STElevation = Array.Empty<double> ();

                string emptyArraysSaved = physiology.Save ();

                Assert.AreEqual (string.Empty, GetFieldValue (emptyArraysSaved, "P_Amplitude"));
                Assert.AreEqual (string.Empty, GetFieldValue (emptyArraysSaved, "P2_Amplitude"));
                Assert.AreEqual (string.Empty, GetFieldValue (emptyArraysSaved, "Q_Amplitude"));
                Assert.AreEqual (string.Empty, GetFieldValue (emptyArraysSaved, "R_Amplitude"));
                Assert.AreEqual (string.Empty, GetFieldValue (emptyArraysSaved, "S_Amplitude"));
                Assert.AreEqual (string.Empty, GetFieldValue (emptyArraysSaved, "R2_Amplitude"));
                Assert.AreEqual (string.Empty, GetFieldValue (emptyArraysSaved, "T_Amplitude"));
                Assert.AreEqual (string.Empty, GetFieldValue (emptyArraysSaved, "ST_Elevation"));
            } finally {
                physiology.Dispose ();
            }
        }

        private static double [] CreateAmplitude (double startValue) {
            double [] amplitude = new double [AmplitudeLength];
            for (int i = 0; i < AmplitudeLength; i++)
                amplitude [i] = startValue + i;

            return amplitude;
        }

        private static double [] CreateElevation (double startValue) {
            double [] elevation = new double [ElevationLength];
            for (int i = 0; i < ElevationLength; i++)
                elevation [i] = startValue + i;

            return elevation;
        }
        
        private static string InvariantValues (double [] values) =>
            string.Join (", ", values.Select (value => value.ToString (CultureInfo.InvariantCulture)));

        private static string? GetFieldValue (string content, string fieldName) {
            foreach (string line in content.Split (Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)) {
                string field = line.Trim ();
                if (field.StartsWith ($"{fieldName}:", StringComparison.Ordinal))
                    return field.Substring (fieldName.Length + 1);
            }

            return null;
        }
    }
}