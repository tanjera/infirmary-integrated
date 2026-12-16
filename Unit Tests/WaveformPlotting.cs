using System.Collections.Generic;
using II.Waveform;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tests {
    [TestClass]
    public class WaveformPlotting {
        [TestMethod]
        public void AmplifyModifiesOriginalVertices () {
            Vertex first = new (2, Vertex.Waveforms.P);
            Vertex second = new (-3, Vertex.Waveforms.R);
            Vertex unmatched = new (4, Vertex.Waveforms.T);
            List<Vertex> vertices = new () { first, second, unmatched };
            List<(Vertex.Waveforms, double)> factors = new () {
                (Vertex.Waveforms.P, 2),
                (Vertex.Waveforms.R, 0),
                (Vertex.Waveforms.P, -3)
            };

            List<Vertex> result = Plotting.Amplify (vertices, factors);

            Assert.AreSame (vertices, result);
            Assert.AreSame (first, vertices [0]);
            Assert.AreEqual (-12d, first.Y);
            Assert.AreEqual (0d, second.Y);
            Assert.AreEqual (4d, unmatched.Y);
        }

        [TestMethod]
        public void AmplifyHandlesEmptyInputs () {
            List<Vertex> vertices = new () { new Vertex (2, Vertex.Waveforms.P) };
            Assert.AreSame (vertices, Plotting.Amplify (vertices, new ()));
            Assert.AreEqual (2d, vertices [0].Y);

            List<Vertex> empty = new ();
            Assert.AreSame (empty, Plotting.Amplify (empty, new () { (Vertex.Waveforms.P, 2) }));
            Assert.AreEqual (0, empty.Count);
        }
    }
}