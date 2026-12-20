using System.Collections.Generic;
using II;
using II.Drawing;
using II.Waveform;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tests {
    [TestClass]
    public class WaveformPlotting {
        [TestMethod]
        public void AmplifyModifiesOriginalVertices () {
            PointD first = new (0, 2);
            PointD second = new (1, -3);
            PointD unmatched = new (2, 4);
            List<PointD> vertices = new () { first, second, unmatched };
            Plot reference = new () {
                Vertices = new () {
                    new Vertex (2, Vertex.Waveforms.P),
                    new Vertex (-3, Vertex.Waveforms.R),
                    new Vertex (4, Vertex.Waveforms.T)
                }
            };
            Physiology physiology = new (null) { PAmplitude = new [] { -6d }, RAmplitude = new [] { 0d } };

            List<PointD> result = Plotting.AmplifyElectrophysiology (vertices, reference, physiology, new Lead (Lead.Values.ECGI));

            Assert.AreSame (vertices, result);
            Assert.AreSame (first, vertices [0]);
            Assert.AreEqual (-12d, first.Y);
            Assert.AreEqual (0d, second.Y);
            Assert.AreEqual (4d, unmatched.Y);
        }

        [TestMethod]
        public void AmplifyHandlesEmptyInputs () {
            List<PointD> vertices = new () { new PointD (0, 2) };
            Plot reference = new () { Vertices = new () { new Vertex (2, Vertex.Waveforms.P) } };
            Physiology physiology = new (null);
            Lead lead = new (Lead.Values.ECGI);
            Assert.AreSame (vertices, Plotting.AmplifyElectrophysiology (vertices, reference, physiology, lead));
            Assert.AreEqual (2d, vertices [0].Y);

            List<PointD> empty = new ();
            Assert.AreSame (empty, Plotting.AmplifyElectrophysiology (empty, reference, physiology, lead));
            Assert.AreEqual (0, empty.Count);

            reference.Vertices.Clear ();
            Assert.AreSame (vertices, Plotting.AmplifyElectrophysiology (vertices, reference, physiology, lead));
            Assert.AreEqual (2d, vertices [0].Y);
        }
    }
}