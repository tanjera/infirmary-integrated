/* Waveform.Plotting.cs
 * Infirmary Integrated
 * By Ibi Keller (Tanjera), (c) 2023
 */

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using II.Drawing;

namespace II.Waveform {
    public static class Plotting {
        /*
	     * Shaping and point plotting functions
	     */

        public static PointD Last (List<PointD> _Original) {
            if (_Original.Count < 1)
                return new PointD (0, 0);
            else
                return _Original [_Original.Count - 1];
        }

        public static List<PointD> Multiply (List<PointD> _Original, double _Coeff) {
            for (int i = 0; i < _Original.Count; i++)
                _Original [i] = new PointD (_Original [i].X, _Original [i].Y * _Coeff);

            return _Original;
        }

        public static List<PointD> TransformToLead (List<PointD> original, double coeff) {
            // Adding function signature for clarity in how the rendering pipeline transforms waveforms according
            // to the lead coefficient.
            return Multiply (original, coeff);
        }

        public static List<PointD> AmplifyHemodynamics (List<PointD> original, Plot reference, Physiology p) {
            // Modify each vertex in place for a single hemodynamic waveform, assuming the hemodynamic progression
            // is presented in sections of null/default -> systolic -> diastolic -> null/default
            
            // Amplitude changes are ramped in/out for the section at its boundaries. Spillover of amplification
            // (systolic <-> diastolic) implemented

            double edgeSmooth = 0.1d;                               // The % of the section to lerp/smooth
            int totSys = 0, totDiast = 0;
            int stSys = -1, endSys = -1, stDiast = -1, endDiast = -1;
            int totVert = System.Math.Min (original.Count, reference.Vertices.Count);

            // Iterate forwards, get totals and starting section indices
            for (int i = 0; i < totVert; i++) {
                if (reference.Vertices[i].Waveform == Vertex.Waveforms.Systolic) {
                    totSys += 1;
                    if (stSys < 0) {
                        stSys = i;
                    }
                } else if (reference.Vertices[i].Waveform == Vertex.Waveforms.Diastolic){
                    totDiast +=1;
                    if (stDiast < 0) {
                        stDiast = i;
                    }
                }
            }
            
            // Iterate backwards, get ending section indices
            for (int i = totVert - 1; i >= 0; i--) {   
                if (endSys < 0 && reference.Vertices[i].Waveform == Vertex.Waveforms.Systolic) {
                    endSys = i;
                } else if (endDiast < 0 && reference.Vertices[i].Waveform == Vertex.Waveforms.Diastolic){
                    endDiast = i;
                }
            }

            // Iterate over vertices, amplify as needed and apply smoothing implementation
            for (int i = 0; i < totVert; i++) {
                switch (reference.Vertices[i].Waveform) {
                    
                    case Vertex.Waveforms.Systolic:
                        // Note: smoothing the start of systole just gives visual artifact- don't do it
                        
                        if (i > System.Math.Floor(endSys - (totSys * edgeSmooth))) {
                            // Smooth the end edge of systole with growing effect of diastolic amplitude
                            double il = Math.InverseLerp (endSys, System.Math.Floor (endSys - (totSys * edgeSmooth)), i);
                            original [i].Y = (original[i].Y * (1 - il) * (p.DiastolicAmplitude ?? 1d)) 
                                             + (original[i].Y * (p.SystolicAmplitude ?? 1d) * il);
                        } else {
                            // Apply amplitude to main/center range of systole
                            original [i].Y *= p.SystolicAmplitude ?? 1d;
                        }
                        break;
                    
                    case Vertex.Waveforms.Diastolic:
                        
                        if (i < System.Math.Ceiling(stDiast - (totDiast * edgeSmooth))) {
                            // Smooth the starting edge of diastole
                            double il = Math.InverseLerp (stDiast, System.Math.Ceiling (stDiast + (totDiast * edgeSmooth)), i);
                            original [i].Y = (original[i].Y * (1 - il) * (p.SystolicAmplitude ?? 1d)) 
                                             + (original[i].Y * (p.DiastolicAmplitude ?? 1d) * il);
                        } else if (i > System.Math.Floor(endDiast - (totDiast * edgeSmooth))) {
                            // Smooth the end edge of diastole
                            double il = Math.InverseLerp (endDiast, System.Math.Floor (endDiast - (totDiast * edgeSmooth)), i);
                            original [i].Y = (original[i].Y * (1 - il)) + (original[i].Y * (p.DiastolicAmplitude ?? 1d) * il);
                        } else {
                            // Apply amplitude to main/center range of diastole
                            original [i].Y *= p.DiastolicAmplitude ?? 1d;
                        }
                        
                        break;
                }
            }
            
            return original;
        }
        
        public static List<PointD> AmplifyElectrophysiology (List<PointD> original, Plot reference, Physiology p, Lead l) {
            // Modify each vertex in place, applying every matching factor in list order.
            
            /* Note re: amplitude effects for waves that do *not* return to baseline (such as Q/R/S):
             * Decreasing amplitude of the wave (e.g. Q) will not have visual effect on the complex because the following
             * wave will still start at the unmodified point... so to "reduce Q wave amplitude", the R wave will also
             * need amplitude reduction **in the portion from the end of Q to the isoelectric line**
             *
             * Note re: isolating waves on individual sides of the isoelectric line: leads are calculated based on a
             * lead coefficient, so what presents as a downward deflection (Q wave) may actually be an upward deflection
             * (R wave) in the opposite lead.
             *
             * The solo P wave (not bifid) and the T wave should *not* present this problem because they can stand alone,
             * but the QRS complex will need deeper consideration on handling individual waves' amplitude modifications.
             */
            
            double? endQ = null, 
                endR = null,
                endS = null;

            bool hasQ = reference.Vertices.Any(v => v.Waveform == Vertex.Waveforms.Q);
            bool isQRSFlipped = Draw.BaseLeadAxisFlipped (l, p.CardiacAxis);
            
            for (int i = 0; i < original.Count && i < reference.Vertices.Count; i++) {
                switch (reference.Vertices [i].Waveform) {
                    
                    /* Waves can be flipped due to the BaseLeadCoefficient (bool BaseLeadFlip())
                     * Also, not all QRS complexes actually have a Q wave, and may start at R... but on a flipped
                     * rendering, it would be called a Q wave (and Q coefficients should apply).
                     *
                     * The 4 most common circumstances for drawing that we have are:
                     * !hasQ && !isFlipped: RS (maybe R`)
                     * hasQ && !isFlipped: QRS
                     * !hasQ && isFlipped: QR (maybe SR')
                     * hasQ && isFlipped: RS (maybe R')
                     */
                    
                    case Vertex.Waveforms.P:
                        original[i].Y *= p.PAmplitude?[(int)l.Value] ?? 1d;
                        break;
                    
                    case Vertex.Waveforms.P2:
                        // Bifid P waves may be drawn separately or be pre-notched
                        // Do not blend (no need if notched!) so behavior remains consistent/expected.
                        original[i].Y *= p.P2Amplitude?[(int)l.Value] ?? 1d;
                        break;
                    
                    case Vertex.Waveforms.Q:
                        if (!isQRSFlipped)
                            original[i].Y *= p.QAmplitude?[(int)l.Value] ?? 1d;
                        else {
                            original[i].Y *= p.RAmplitude?[(int)l.Value] ?? 1d;
                        }
                        break;
                    
                    case Vertex.Waveforms.R:
                        // See note above about needing to blend QRS wave transformations
                        if (endQ is null)
                            endQ = original[i].Y;

                        // Blends QAmp into this R wave if on the same side of isoelectric
                        if ((endQ > 0 && original [i].Y > 0) || (endQ < 0 && original [i].Y < 0)) {
                            if (!isQRSFlipped) {
                                original [i].Y *= p.QAmplitude? [(int)l.Value] ?? 1d;
                            } else {
                                original[i].Y *= hasQ ? p.RAmplitude?[(int)l.Value] ?? 1d : 1d;
                            }
                        }

                        if (!isQRSFlipped) {
                            original [i].Y *= p.RAmplitude? [(int)l.Value] ?? 1d;
                        } else {
                            // On flipped leads, the R wave becomes S... (or Q if no Q wave)
                            original [i].Y *= hasQ ? p.SAmplitude? [(int)l.Value] ?? 1d : p.QAmplitude? [(int)l.Value] ?? 1d;
                        }

                        break;
                    
                    case Vertex.Waveforms.S:
                        // See note above about needing to blend QRS wave transformations
                        if (endR is null)
                            endR = original[i].Y;

                        // Blends RAmp into this S wave if on the same side of isoelectric
                        if ((endR > 0 && original [i].Y > 0) || (endR < 0 && original [i].Y < 0)) {
                            if (!isQRSFlipped) {
                                original [i].Y *= p.RAmplitude? [(int)l.Value] ?? 1d;
                            } else {
                                original [i].Y *= hasQ ? p.SAmplitude? [(int)l.Value] ?? 1d : p.QAmplitude? [(int)l.Value] ?? 1d;
                            }
                        }

                        if (!isQRSFlipped) {
                            original [i].Y *= p.SAmplitude? [(int)l.Value] ?? 1d;
                        } else {
                            // On flipped leads, the S wave becomes R2... (or R if no Q wave)
                            original [i].Y *= hasQ ? p.R2Amplitude? [(int)l.Value] ?? 1d : p.RAmplitude? [(int)l.Value] ?? 1d;
                        }

                        break;
                    
                    case Vertex.Waveforms.R2:
                        // See note above about needing to blend QRS wave transformations
                        if (endS is null)
                            endS = original[i].Y;

                        // Blends SAmp into this R' wave if on the same side of isoelectric
                        if ((endS > 0 && original[i].Y > 0) || (endS < 0 && original[i].Y < 0))
                            original[i].Y *= p.SAmplitude?[(int)l.Value] ?? 1d;

                        if (!isQRSFlipped) {
                            original [i].Y *= p.R2Amplitude? [(int)l.Value] ?? 1d;
                        } else {
                            // On flipped leads, the R2 wave becomes ... ?! not applicable ?! (or S if no Q wave)
                            original [i].Y *= hasQ ? 1d : p.SAmplitude? [(int)l.Value] ?? 1d;
                        }

                        break;
                    
                    case Vertex.Waveforms.T:
                        original[i].Y *= p.TAmplitude?[(int)l.Value] ?? 1d;
                        break;
                }
            }

            // Return the original list; vertices without matching factors remain unchanged.
            return original;
        }
        
        
        public static List<PointD> Offset (List<PointD> original, Plot reference, Physiology p, Lead l) {
            // Modify each vertex in place, applying every matching factor in list order.
            
            for (int i = 0; i < original.Count && i < reference.Vertices.Count; i++) {
                switch (reference.Vertices [i].Waveform) {
                    case Vertex.Waveforms.ST:
                        original[i].Y += p.STElevation?[(int)l.Value] ?? 1d;
                        break;
                }
            }

            // Return the original list; vertices without matching factors remain unchanged.
            return original;
        }

        public static List<PointD> Concatenate (List<PointD> _Original, List<PointD> _Addition, double _Amplitude = 1d) {
            Concatenate (ref _Original, _Addition, _Amplitude);
            return _Original;
        }

        public static void Concatenate (ref List<PointD> _Original, List<PointD> _Addition, double _Amplitude = 1d) {
            /* Offsets the X value of a Point[] so that it can be placed at the end
             * of an existing Point[] and continue from that point on. */

            // Nothing to add? Return something.
            if ((_Original.Count == 0 && _Addition.Count == 0) || (_Addition.Count == 0))
                return;

            double _Offset = 0d;
            if (_Original.Count == 0)
                _Offset = 0;
            else if (_Original.Count > 0)
                _Offset = _Original [_Original.Count - 1].X;

            foreach (PointD eachVector in _Addition)
                _Original.Add (new PointD (
                    eachVector.X + _Offset,
                    eachVector.Y * _Amplitude));
        }

        public static List<PointD> Stretch (Plot _Addition, double _Length) {
            int lengthAddition = (_Addition.Vertices.Count - 1) * _Addition.DrawResolution;
            double lengthCoeff = (_Length * 1000) / lengthAddition;

            List<PointD> _Output = new ();
            for (int i = 0; i < _Addition.Vertices.Count; i++)
                _Output.Add (new PointD (
                    (double)_Addition.DrawResolution / 1000 * i * lengthCoeff,
                    _Addition.Vertices [i].Y));

            return _Output;
        }

        public static List<PointD> StretchBySystoleRatio (Plot _Addition, Physiology _P) {
            // Interpolate desired length of waveform in seconds to draw from:
            // Patient model's systolic time compared to waveform systolic time
            // extrapolated 't' to ratio of waveform length versus waveform's systolic portion of length 
            
            int ptSystole = (int)(_P.GetSystoleSeconds * 1000d);

            double length;

            if (_Addition.SystoleLength == 0 || ptSystole == 0) {   // Upstream error
                length = _P.GetHRInterval;
            } else {
                double ratioPatientToPlot = (double)ptSystole / (double)_Addition.SystoleLength;
                length = _Addition.LengthSeconds * ratioPatientToPlot;
            }

            return Stretch (_Addition, length);
        }

        public static List<PointD> Normalize (List<PointD> _Addition, double _Min, double max) {
            if (_Addition.Count == 0)
                return new List<PointD> ();

            double oldMin = _Addition [0].Y,
                  oldMax = _Addition [0].Y;

            // Obtain existing minimum and maximum
            for (int i = 0; i < _Addition.Count; i++) {
                oldMin = (_Addition [i].Y < oldMin) ? _Addition [i].Y : oldMin;
                oldMax = (_Addition [i].Y > oldMax) ? _Addition [i].Y : oldMax;
            }

            // Rescale (min-max normalization) of vertex set
            List<PointD> output = new ();
            for (int i = 0; i < _Addition.Count; i++) {
                output.Add (new PointD (
                    _Addition [i].X,
                    (_Min + (((_Addition [i].Y - oldMin) * (max - _Min)) / (oldMax - oldMin)))));
            }

            return output;
        }

        public static List<PointD> Convert (Plot _Addition) {
            List<PointD> _Output = new ();
            for (int i = 0; i < _Addition.Vertices.Count; i++)
                _Output.Add (new PointD (
                    (double)_Addition.DrawResolution / 1000 * i,
                    _Addition.Vertices [i].Y));

            return _Output;
        }

        public static double Slope (PointD _P1, PointD _P2) {
            return ((_P2.Y - _P1.Y) / (_P2.X - _P1.X));
        }

        public static PointD Bezier (PointD _Start, PointD _Control, PointD _End, double percent) {
            return (_Start * ((1 - percent) * (1 - percent)))
                + (_Control * (2 * percent * (1 - percent)))
                + (_End * (percent * percent));
        }

        public static List<PointD> Curve (int drawResolution, double length, double mVMiddle, double mVEnd, PointD start) {
            if (length < 0)
                return new List<PointD> ();

            int i;
            double x;
            List<PointD> result = new ();
            double resolution = (2 * (drawResolution / 1000d)) / length;

            for (i = 1; (x = i * resolution) <= 1; i++)
                result.Add (Bezier (new PointD (0, start.Y), new PointD (length / 4, mVMiddle), new PointD (length / 2, mVMiddle), x));

            for (i = 1; (x = i * resolution) <= 1; i++)
                result.Add (Bezier (new PointD (length / 2, mVMiddle), new PointD (length / 4 * 3, mVMiddle), new PointD (length, mVEnd), x));

            result.Add (new PointD (length, mVEnd));        // Finish the curve

            return result;
        }

        public static List<PointD> Peak (int drawResolution, double length, double mV, double mVEnd, PointD start) {
            if (length < 0)
                return new List<PointD> ();

            int i;
            double x;
            List<PointD> result = new ();
            
            double resolution = (2 * (drawResolution / 1000d)) / length;

            for (i = 1; (x = i * resolution) <= 1; i++)
                result.Add (Bezier (new PointD (0, start.Y), new PointD (length / 3, (double)mV / 1), new PointD (length / 2, mV), x));

            for (i = 1; (x = i * resolution) <= 1; i++)
                result.Add (Bezier (new PointD (length / 2, mV), new PointD (length / 5 * 3, mV / 1), new PointD (length, mVEnd), x));

            result.Add (new PointD (length, mVEnd));        // Finish the curve

            return result;
        }
        
        public static List<PointD> BifidPeak (int drawResolution, double length,
            double mV1, double mV2, double? mVNotch, double mVEnd, PointD start) {
            List<PointD> result = new ();
            if (length <= 0 || drawResolution <= 0)
                return result;

            double notch = mVNotch ?? ((mV1 + mV2) / 2);
            
            PointD[] points = {
                new PointD (0, start.Y),
                new PointD (length / 4, mV1),
                new PointD (length / 2, notch),
                new PointD (length * 3 / 4, mV2),
                new PointD (length, mVEnd)
            };

            int samples = System.Math.Max (1, (int)System.Math.Ceiling ((length / 4) / (drawResolution / 1000d)));
            for (int segment = 0; segment < 4; segment++) {
                PointD a = points [segment];
                PointD b = points [segment + 1];
                PointD control = new PointD ((a.X + b.X) / 2,
                    segment % 2 == 0 ? b.Y : a.Y);

                for (int i = 1; i <= samples; i++)
                    result.Add (Bezier (a, control, b, (double)i / samples));
            }

            return result;
        }
        
        public static List<PointD> Line (int drawResolution, double length, double mV, PointD start) {
            if (length < 0)
                return new List<PointD> ();

            List<PointD> result = new ();
            PointD begin = new (0, start.Y);
            PointD end = new (length, mV);

            for (double x = 0; x <= length; x += (drawResolution / 1000d))
                result.Add (PointD.Lerp (begin, end, x / length));

            return result;
        }
    }
}