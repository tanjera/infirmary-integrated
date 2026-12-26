/* Strip.cs
 * Infirmary Integrated
 * By Ibi Keller (Tanjera), (c) 2017-2026
 *
 * Actual management of geometric plotting of waveforms as a single tracing is in Strip.cs.
 * Concatenation of waveform complexes, overwriting and underwriting (combining) wave points,
 * marquee scrolling of the waveforms, managing and resizing a future edge buffer (important
 * for continuity of drawing) and cleaning old data points from data collections.
 */

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using II.Drawing;
using II.Waveform;

namespace II.Rhythm {

    public class Strip {
        /* Default variables for easy modification of multiple measurement/tracing functions */
        public const double DefaultLength = 6.0d;
        public const double DefaultBufferLength = .2d;
        public const double DefaultRespiratoryCoefficient = 3d;

        /* Default offsets and amplitudes */
        public const double DefaultOffsetReferenceZero = -0.015d;      // Accounts for line thickness, for clarity

        /* Reference pressures for scaling transduced waveforms based on systolic/diastolic */
        public const int DefaultAutoScaleIterations = 10;
        public const double DefaultScaleMargin = 0.2d;
        public const int DefaultScaleMinABP = 0;
        public const int DefaultScaleMinPA = -10;
        public const int DefaultScaleMaxABP = 200;
        public const int DefaultScaleMaxPA = 50;

        /* Treat FHR and TOCO similarly to transduced waveforms to prevent auto-scaling */
        public const int DefaultScaleMinFHR = 30;
        public const int DefaultScaleMaxFHR = 240;
        public const int DefaultScaleMinToco = 0;
        public const int DefaultScaleMaxToco = 100;

        /* Variables for real-time strip tracing processing */
        public double Length = 6.0d;                      // Strip length in seconds
        public double DisplayLength = 6.0d;

        /* Coefficients for decreasing tracing resolution (performance vs quality) */
        public int ResolutionCardiac = 1;
        public int ResolutionRespiratory = 3;
        public int ResolutionObstetric = 100;

        private double _forwardBuffer = 1.0d;              // Coefficient of Length to draw into future as "now" for buffer
        
        /* References and variables for time resolution */
        public Timer? TimerSimulation; 
        private ulong? _scrolledLast;

        public Offsets Offset = Offsets.Center;
        public double Amplitude = 1d;

        public bool ScaleAuto;
        public double ScaleMargin = DefaultScaleMargin;
        public int ScaleMin;                              // For scaling waveforms to pressure limits
        public int ScaleMax;
        
        /* Data structures for tracing information */
        public bool PacerDetection = true;

        public Lead? Lead;
        public readonly object LockEvents = new ();
        public List<Event>? Events;
        public readonly object LockPoints = new ();
        public List<PointD>? Points;                      // Clinical waveform tracing points
        

        public enum Offsets {
            Center,
            Stretch,
            Scaled
        }

        public Strip (Lead.Values lead, Timer? timer) {
            double length = IsRespiratory ? DefaultLength * DefaultRespiratoryCoefficient : DefaultLength;
            Initialize (lead, length, length, timer);
        }

        public Strip (Lead.Values lead, double length, Timer? timer)
            => Initialize (lead, length, length, timer);

        public Strip (Lead.Values lead, double length, double displayLength, Timer? timer)
            => Initialize (lead, length, displayLength, timer);

        public void Initialize (Lead.Values lead, double length, double displayLength, Timer? timer) {
            Lead = new Lead (lead);
            TimerSimulation = timer;
            
            Length = length;
            DisplayLength = displayLength;

            lock (LockPoints)
                Points = new List<PointD> ();
            
            lock (LockEvents)
                Events = new List<Event> ();

            SetScale ();
            SetOffset ();
        }

        public bool IsECG {
            get {
                if (Lead is null)
                    return false;

                return Lead.Value == Lead.Values.ECGI || Lead.Value == Lead.Values.ECGII
                    || Lead.Value == Lead.Values.ECGIII || Lead.Value == Lead.Values.ECGAVR
                    || Lead.Value == Lead.Values.ECGAVL || Lead.Value == Lead.Values.ECGAVF
                    || Lead.Value == Lead.Values.ECGV1 || Lead.Value == Lead.Values.ECGV2
                    || Lead.Value == Lead.Values.ECGV3 || Lead.Value == Lead.Values.ECGV4
                    || Lead.Value == Lead.Values.ECGV5 || Lead.Value == Lead.Values.ECGV6;
            }
        }

        public bool IsCardiac {
            get {
                if (Lead is null)
                    return false;

                return Lead.Value == Lead.Values.ECGI || Lead.Value == Lead.Values.ECGII
                    || Lead.Value == Lead.Values.ECGIII || Lead.Value == Lead.Values.ECGAVR
                    || Lead.Value == Lead.Values.ECGAVL || Lead.Value == Lead.Values.ECGAVF
                    || Lead.Value == Lead.Values.ECGV1 || Lead.Value == Lead.Values.ECGV2
                    || Lead.Value == Lead.Values.ECGV3 || Lead.Value == Lead.Values.ECGV4
                    || Lead.Value == Lead.Values.ECGV5 || Lead.Value == Lead.Values.ECGV6
                    || Lead.Value == Lead.Values.ABP
                    || Lead.Value == Lead.Values.CVP
                    || Lead.Value == Lead.Values.IABP
                    || Lead.Value == Lead.Values.IAP
                    || Lead.Value == Lead.Values.ICP
                    || Lead.Value == Lead.Values.PA
                    || Lead.Value == Lead.Values.SPO2;
            }
        }

        public bool IsRespiratory {
            get {
                if (Lead is null)
                    return false;

                return Lead.Value == Lead.Values.ETCO2
                    || Lead.Value == Lead.Values.RR;
            }
        }

        public bool IsObstetric {
            get {
                if (Lead is null)
                    return false;

                return Lead.Value == Lead.Values.FHR
                    || Lead.Value == Lead.Values.Toco;
            }
        }

        public bool CanScale {
            get {
                if (Lead is null)
                    return false;

                return Lead.Value == Lead.Values.ABP
                    || Lead.Value == Lead.Values.PA;
            }
        }

        public void SetLead (Lead.Values lead) {
            Lead = new Lead (lead);
            Length = IsRespiratory ? DefaultLength * DefaultRespiratoryCoefficient : DefaultLength;

            SetScale ();
            SetOffset ();
        }

        private void SetScale () {
            switch (Lead?.Value) {
                default: break;
                case Lead.Values.ABP:
                    ScaleAuto = true;
                    ScaleMin = DefaultScaleMinABP;
                    ScaleMax = DefaultScaleMaxABP;
                    break;

                case Lead.Values.PA:
                    ScaleAuto = false;
                    ScaleMin = DefaultScaleMinPA;
                    ScaleMax = DefaultScaleMaxPA;
                    break;
            }
        }

        public void SetAutoScale (Physiology? p) {
            if (p is null || !CanScale || !ScaleAuto)
                return;

            int peak = 0;
            int trough = 0;

            int j = 0;

            lock (p.LockListPhysiologyEvents) {
                for (int i = p.ListPhysiologyEvents.Count; i > 0 && j < DefaultAutoScaleIterations;) {
                    i--;

                    if (p.ListPhysiologyEvents [i].EventType != Physiology.PhysiologyEventTypes.CardiacVentricularElectric)
                        continue;
                    else
                        j++;

                    switch (Lead.Value) {
                        default: return;
                        case Lead.Values.ABP:
                            peak += p.ListPhysiologyEvents [i].Vitals.ASBP;
                            trough += p.ListPhysiologyEvents [i].Vitals.ADBP;
                            break;

                        case Lead.Values.PA:
                            peak += p.ListPhysiologyEvents [i].Vitals.PSP;
                            trough += p.ListPhysiologyEvents [i].Vitals.PDP;
                            break;
                    }
                }
            }

            trough /= DefaultAutoScaleIterations;
            peak /= DefaultAutoScaleIterations;

            ScaleMin = trough - (int)(trough * DefaultScaleMargin);
            ScaleMax = peak + (int)(peak * DefaultScaleMargin);
        }

        private void SetOffset () {
            /* Define yOffset based on lead type; pressure waveforms offset down, electric remains centered */
            switch (Lead?.Value) {
                default:
                    Offset = Offsets.Center;
                    Amplitude = 1f;
                    break;

                case Lead.Values.ETCO2:
                case Lead.Values.SPO2:
                case Lead.Values.IABP:
                    Offset = Offsets.Stretch;
                    break;

                case Lead.Values.FHR:
                case Lead.Values.Toco:
                    Offset = Offsets.Stretch;
                    ScaleMargin = 0.05d;
                    break;

                case Lead.Values.ABP:
                case Lead.Values.PA:
                    Offset = Offsets.Scaled;
                    break;

                case Lead.Values.CVP:
                    Offset = Offsets.Center;
                    Amplitude = 0.5f;
                    break;

                case Lead.Values.IAP:
                case Lead.Values.ICP:
                    Offset = Offsets.Center;
                    break;
            }
        }

        private void SetForwardBuffer (Physiology patient, bool onClear = false) {
            /* Set the forward edge buffer (a coefficient of lengthSeconds!) to be the length of x beats/breaths
             * Note: forwardBuffer is needed to give the current on-screen polyline tracing an "end" point- if the
             * line doesn't have an "end" to draw to *off*-screen, then it will look like the tracing stops
             * in the user's visual space, then when a new beat is drawn, it will connect to the off-screen beat
             * in a visually glitchy way. The biggest downside to a high forwardBuffer is that it increases latency
             * on a new tracing's time from draw to being visible to the user! The user needs to wait for the
             * forwardBuffer portion to scroll into the visual space...
             */
            int b = 1;              // Beats/breaths to draw forwardBuffer out by
            
            if (IsCardiac)
                _forwardBuffer = System.Math.Max (1 + (b * (patient.GetHRInterval / Length)),
                    (onClear ? 1.1f : _forwardBuffer));
            else if (IsRespiratory)
                _forwardBuffer = System.Math.Max (1 + (b * (patient.GetRRInterval / Length)),
                    (onClear ? 1.1f : _forwardBuffer));
            else if (IsObstetric)
                _forwardBuffer = System.Math.Max (1 + (patient.ObstetricContractionFrequency / Length),
                    (onClear ? 1.1f : _forwardBuffer));
        }

        public void DecreaseAmplitude ()
            => Amplitude = System.Math.Max (Amplitude - 0.2d, 0.2d);

        public void IncreaseAmplitude ()
            => Amplitude = System.Math.Min (Amplitude + 0.2d, 2.0d);

        public Task Reset () {
            lock (LockPoints)
                Points?.Clear ();
            
            lock (LockEvents)
                Events?.Clear ();

            return Task.CompletedTask;
        }

        public void ClearFuture (Physiology? patient) {
            if (patient is null)
                return;
            
            SetForwardBuffer (patient, true);         // Since accounting for forward edge buffer, recalculate
            
            lock (LockPoints) {
                if (Points is not null) {
                    for (int i = Points.Count - 1; i >= 0; i--) {
                        /* Must account for forwardEdgeBuffer... otherwise will cause period of "asystole"
                         * Also **must** have a grace period coefficient for forwardBuffer - otherwise was
                         * erasing waveforms as they were being added to List<PointD> */
                        if (Points [i].X > (Length * _forwardBuffer * 1.5))
                            Points.RemoveAt (i);
                    }
                }
            }

            lock (LockEvents) {
                if (Events is not null) {
                    for (int i = Events.Count - 1; i >= 0; i--) {
                        // Events are singular points in time; can forego the grace period coefficient
                        if (Events [i].X > (Length * _forwardBuffer))
                            Events.RemoveAt (i);
                    }
                }
            }
        }

        public PointD Last (List<PointD>? @in) {
            if (@in is null || @in.Count < 1)
                return new PointD ((double)Length, 0);
            else
                return @in [@in.Count - 1];
        }

        public void Concatenate (List<PointD> addition) {
            if (Points is null || addition.Count == 0)
                return;

            double offsetX = Last (Points).X;
            lock (LockPoints) {
                for (int i = 0; i < addition.Count; i++)
                    Points.Add (new PointD (addition [i].X + offsetX, addition [i].Y));
            }
        }

        // Splices in a set of points, replacing the existing set of points in that time (x-axis)
        public void Replace (List<PointD> splice) {
            if (Points is null || splice.Count == 0)
                return;

            // Offset the splice to meet the leading/future edge of the strip
            for (int i = 0; i < splice.Count; i++)
                splice [i].X += Length * _forwardBuffer;

            lock (LockPoints) {
                Points.RemoveAll (p => { return p.X > splice [0].X && p.X < splice.Last ().X; });
                Points.AddRange (splice);
            }
        }

        // Splice in a set of points *after* the Y value supercedes the original strip's Y value (used to transition)
        public void ReplaceAtOver (List<PointD> splice, bool dirUp = true) {
            if (Points is null || splice.Count == 0)
                return;

            // Offset the splice to meet the leading/future edge of the strip
            for (int i = 0; i < splice.Count; i++)
                splice [i].X += Length * _forwardBuffer;

            // Sort the splice and the Points so we can walk through them
            splice.Sort (delegate (PointD p1, PointD p2) {
                if (p1 is null && p2 is null) return 0;
                else if (p1 is null) return -1;
                else if (p2 is null) return 1;
                else return p1.X.CompareTo (p2.X);
            });

            if (Points.Count == 0
                || Points.Min (x => x.X) > splice.Last ().X
                || Points.Max (x => x.X) < splice.First ().X) {
                // Utilizes the regular Replace() routine... calling the whole routine would shift the offset again...
                lock (LockPoints) {
                    Points.RemoveAll (p => { return p.X > splice [0].X && p.X < splice.Last ().X; });
                    Points.AddRange (splice);
                }

                return;
            }

            lock (LockPoints) {
                Points.Sort (delegate (PointD p1, PointD p2) {
                    if (p1 is null && p2 is null) return 0;
                    else if (p1 is null) return -1;
                    else if (p2 is null) return 1;
                    else return p1.X.CompareTo (p2.X);
                });

                double spliceStart = splice.First ().X,
                    spliceEnd = splice.Last ().X;

                bool isReplacing = false;
                int lastPoint = 0, lastSplice = 0;

                for (int i = 0, j = 0; i < Points.Count && j < splice.Count; i++) {
                    if (Points [i].X > spliceStart && Points [i].X < spliceEnd) {
                        // Sync i (Points) with j (splice) based on X axis
                        while (Points [i].X > splice [j].X && j < splice.Count - 1) {
                            j++;
                        }

                        // Once splice's Y axis supercedes/overcomes Points' in the set direction, trigger the replace functionality
                        if ((dirUp && splice [j].Y >= Points [i].Y)
                            || (!dirUp && splice [j].Y <= Points [i].Y)) {
                            isReplacing = true;
                            lastPoint = i;
                            lastSplice = j;
                            break;
                        }
                    }
                }

                if (isReplacing) {
                    Points.RemoveAll (p => { return p.X > Points [lastPoint].X && p.X < splice.Last ().X; });
                    splice.RemoveRange (0, lastSplice);
                    Points.AddRange (splice);
                }
            }
        }

        // Splices in a set of points, combining their Y values
        public void Combine (List<PointD> splice) {
            if (Points is null || splice.Count == 0)
                return;

            // Offset the splice to meet the leading/future edge of the strip
            for (int i = 0; i < splice.Count; i++)
                splice [i].X += Length * _forwardBuffer;

            // Sort the splice and the Points so we can walk through them
            splice.Sort ((p1, p2) => p1.X.CompareTo (p2.X));

            lock (LockPoints) {
                Points.Sort ((p1, p2) => p1.X.CompareTo (p2.X));

                double spliceStart = splice.First ().X,
                    spliceEnd = splice.Last ().X;

                double lastCombine = 0d;

                for (int i = Points.Count - 1, j = splice.Count - 1; i >= 0 && j >= 0; i--) {
                    if (Points [i].X > spliceStart && Points [i].X < spliceEnd) {                                               // Several comparisons to account for different draw resolutions (X intervals)
                        if (i > 0 && (System.Math.Abs (Points [i - 1].X - splice [j].X)
                            < System.Math.Abs (Points [i].X - splice [j].X))) {                                                  // If the next Point is closer in X to the current splice
                            Points [i].Y += lastCombine;                                                                        // Add the last splice to this Point as well
                        } else if (j < splice.Count - 1 && (System.Math.Abs (Points [i].X - splice [j + 1].X)                    // If the next Splice is closer in X to the current Point
                            < System.Math.Abs (Points [i].X - splice [j].X))) {
                            i++;                                                                                                // Repeat the comparison with current Point ...
                            j--;                                                                                                // ... against the next splice
                        } else {                                                                                                // If this Point is closest to this splice
                            lastCombine = splice [j].Y;                                                                         // The new combine amount
                            Points [i].Y += splice [j].Y;                                                                       // And combine them
                            j--;                                                                                                // Iterating to the next splice
                        }
                    }
                }
            }
        }

        // Overlay stronger splice values within the waveforms' shared X range
        public void Underwrite (List<PointD> splice) {
            if (Points is null || splice.Count == 0)
                return;

            // Shift the splice in place to the leading/future edge of the strip
            for (int i = 0; i < splice.Count; i++)
                splice [i].X += Length * _forwardBuffer;

            // Sort the splice and the Points so we can walk through them
            splice.Sort ((p1, p2) => p1.X.CompareTo (p2.X));
            
            lock (LockPoints) {
                Points.Sort ((p1, p2) => p1.X.CompareTo (p2.X));

                if (Points.Count == 0)
                    return;

                // Preserve original Y values for both comparison passes
                List<PointD> refPoints = Points.Select (point => new PointD (point.X, point.Y)).ToList ();
                double referenceStart = refPoints [0].X,
                    referenceEnd = refPoints [refPoints.Count - 1].X,
                    spliceStart = splice [0].X,
                    spliceEnd = splice [splice.Count - 1].X;

                // No overlap means there is nothing to overlay
                if (spliceEnd < referenceStart || spliceStart > referenceEnd)
                    return;

                InterpolationCursor spliceCursor = new (splice);

                // At each reference X, use a stronger same-sign splice Y; zero accepts either sign
                for (int i = 0; i < refPoints.Count; i++) {
                    PointD referencePoint = refPoints [i];

                    if (spliceCursor.TryInterpolateY (referencePoint.X, out double spliceY, out _)
                        && ((referencePoint.Y == 0d && spliceY != 0d)
                            || (referencePoint.Y < 0d && spliceY < referencePoint.Y)
                            || (referencePoint.Y > 0d && spliceY > referencePoint.Y))) {
                        Points [i].Y = spliceY;
                    }
                }

                InterpolationCursor referenceCursor = new (refPoints);

                // Check splice X positions missing from the original reference
                for (int i = 0; i < splice.Count;) {
                    double spliceX = splice [i].X;
                    double spliceY = splice [i].Y;
                    int next = i + 1;

                    // Keep the greatest-magnitude splice Y at this X; retain the first on ties
                    while (next < splice.Count && splice [next].X == spliceX) {
                        if (System.Math.Abs (splice [next].Y) > System.Math.Abs (spliceY))
                            spliceY = splice [next].Y;

                        next++;
                    }

                    // Insert only if its magnitude exceeds the interpolated original, regardless of sign
                    if (referenceCursor.TryInterpolateY (spliceX, out double referenceY, out bool isReferencePoint)
                        && !isReferencePoint
                        && System.Math.Abs (spliceY) > System.Math.Abs (referenceY)) {
                        Points.Add (new PointD (spliceX, spliceY));
                    }

                    i = next;
                }
                
                // Restore X order after inserting splice points
                Points.Sort ((p1, p2) => p1.X.CompareTo (p2.X));
            }
        }

        // Traverse sorted points with nondecreasing X queries, without extrapolating
        private sealed class InterpolationCursor {
            private readonly IReadOnlyList<PointD> _points;
            // Cached left group and next right group; rightEnd is exclusive
            private double _leftX, _leftY;
            private bool _hasLeft, _hasRight;
            private int _rightEnd;
            private double _rightX, _rightFirstY, _rightLastY;

            public InterpolationCursor (IReadOnlyList<PointD> points) {
                this._points = points;

                if (points.Count == 0)
                    return;

                // Prime the first group and, if available, its right neighbor
                LoadGroup (0, out int leftEnd, out _leftX, out _, out _leftY);
                _hasLeft = true;

                if (leftEnd < points.Count) {
                    LoadGroup (leftEnd, out _rightEnd, out _rightX, out _rightFirstY, out _rightLastY);
                    _hasRight = true;
                }
            }

            // Find the exact or interpolated Y at X, advancing through sorted points without extrapolation
            public bool TryInterpolateY (double x, out double y, out bool isExact) {
                y = 0d;
                isExact = false;

                // Reject empty, out-of-range, or behind-cursor queries
                if (!_hasLeft || x < _points [0].X || x > _points [_points.Count - 1].X || x < _leftX)
                    return false;

                // Advance groups until X is at or between the cached neighbors
                while (_hasRight && _rightX < x) {
                    _leftX = _rightX;
                    _leftY = _rightLastY;

                    if (_rightEnd < _points.Count) {
                        int nextGroupStart = _rightEnd;
                        LoadGroup (nextGroupStart, out _rightEnd, out _rightX, out _rightFirstY, out _rightLastY);
                    } else {
                        _hasRight = false;
                    }
                }

                // Exact matches use the last-preferred strongest Y in the group
                if (x == _leftX) {
                    y = _leftY;
                    isExact = true;
                    return true;
                }

                if (_hasRight && x == _rightX) {
                    y = _rightLastY;
                    isExact = true;
                    return true;
                }

                if (!_hasRight || x <= _leftX || x >= _rightX)
                    return false;

                // Interpolate between groups; the right endpoint favors the first point on ties
                y = _leftY + ((x - _leftX) / (_rightX - _leftX) * (_rightFirstY - _leftY));
                return true;
            }

            // Summarize points at one X, selecting strongest Y values with first and last tie preferences
            private void LoadGroup (int start, out int end, out double x, out double firstY, out double lastY) {
                x = _points [start].X;
                end = start + 1;

                // Find the exclusive end of this duplicate-X group
                while (end < _points.Count && _points [end].X == x)
                    end++;

                // Select the strongest Y, preferring the first point on equal magnitudes
                firstY = _points [start].Y;
                for (int i = start + 1; i < end; i++) {
                    if (System.Math.Abs (_points [i].Y) > System.Math.Abs (firstY))
                        firstY = _points [i].Y;
                }

                // Select the strongest Y, preferring the last point on equal magnitudes
                lastY = _points [end - 1].Y;
                for (int i = end - 2; i >= start; i--) {
                    if (System.Math.Abs (_points [i].Y) > System.Math.Abs (lastY))
                        lastY = _points [i].Y;
                }
            }
        }

        public void TrimPoints () {
            lock (LockPoints) {
                Points?.RemoveAll (p => p.X < -Length);
            }
        }

        public void TrimEvents () {
            lock (LockEvents) {
                Events?.RemoveAll (p => p.X < -Length);
            }
        }

        public void SortPoints () {
            lock (LockPoints) {
                Points?.RemoveAll (p => p.X is double.NaN || p.Y is double.NaN);
                Points?.Sort ((p1, p2) => p1.X.CompareTo (p2.X));
            }
        }

        public void SortEvents () {
            lock (LockEvents) {
                Events?.RemoveAll (p => p.X is double.NaN);
                Events?.Sort ((p1, p2) => p1.X.CompareTo (p2.X));
            }
        }
        
        public void Scroll (int? multiplier = 1) {
            multiplier ??= 1;

            // Note: scrollBy is in SECONDS (as double); convert and cast appropriately since Epoch is (ulong?)
            // Note: risk of integer overflow subtracting ulongs!
            double scrollBy = TimerSimulation?.Epoch > _scrolledLast
                ? (((double)((TimerSimulation?.Epoch - _scrolledLast) ?? 0) / 1000) * multiplier ?? 1)
                : (((double)((_scrolledLast - TimerSimulation?.Epoch) ?? 0) / 1000) * multiplier ?? 1);

            _scrolledLast = TimerSimulation?.Epoch;
            
            lock (LockPoints) {
                if (Points is not null) {
                    for (int i = Points.Count - 1; i >= 0; i--)
                        Points [i].X -= scrollBy;
                }
            }

            lock (LockEvents) {
                if (Events is not null) {
                    for (int i = Events.Count - 1; i >= 0; i--)
                        Events [i].X -= scrollBy;
                }
            }
        }

        public List<PointD> Scale (Physiology? p, List<PointD> addition) {
            if (p is null || Lead is null || !CanScale || addition.Count == 0)
                return addition;

            int peak, trough;
            switch (Lead?.Value) {
                default: return addition;

                case Lead.Values.ABP:
                    peak = p.ASBP;
                    trough = p.ADBP;
                    break;

                case Lead.Values.PA:
                    peak = p.PSP;
                    trough = p.PDP;
                    break;
            }

            // Get the existing max values; minimum for scaling should be 0
            double min = 0, max = 0;
            for (int i = 1; i < addition.Count; i++)
                max = (max > addition [i].Y) ? max : addition [i].Y;
            max = (min != max) ? max : 1;           // Scaled waveforms should be 0.0 to 1.0

            // Get new min and max values for the desired tracing
            double newMin = Math.InverseLerp (ScaleMin, ScaleMax, trough);
            double newMax = Math.InverseLerp (ScaleMin, ScaleMax, peak);

            // Run the List<PointD> through the normalization equation
            for (int i = 0; i < addition.Count; i++)
                addition [i] = new PointD (addition [i].X, (((addition [i].Y - min) * ((newMax - newMin) / (max - min))) + newMin));

            return addition;
        }

        public void Add_Baseline (Physiology? p) {
            if (p is null || Lead is null)
                return;

            if (IsCardiac)
                Add_Beat__Cardiac_Baseline (p);
            else if (IsRespiratory)
                Add_Breath__Respiratory_Baseline (p);
            else if (IsObstetric)
                Add_Beat__Obstetric_Baseline (p);
        }

        public void Add_Beat__Cardiac_Baseline (Physiology? p) {
            if (p is null || Lead is null || !IsCardiac)
                return;

            SetForwardBuffer (p);
            TrimPoints ();
            TrimEvents ();

            if (IsECG) {
                // Note: resolution scaling takes place within ECG_Isoelectric()
                p.CardiacRhythm.ECG_Isoelectric (p, this);
            } else if (CanScale) {
                double fill = (Length * _forwardBuffer) - Last (Points).X;
                
                // Interpolate HR Interval (.75 - 5 seconds) to a resolution coefficient of 1 - 10
                // w/ default resolution of 10ms: @ HR 60 bpm, resolve @ 10ms, @ ~12 bpm, resolve @ 100ms 
                // Note: high resolution times (e.g. 100ms) cuts into drawing of following concatenation!
                double length = fill > p.GetHRInterval ? fill : p.GetHRInterval;
                double ilerpHRi = Math.Clamp(Math.InverseLerp (.75, 5, length), 0, 1);
                double scaleRes = Math.Lerp(1, 10, ilerpHRi);
                
                Concatenate (Scale (p, Draw.Flat_Line (length, 0d, scaleRes)));
            } else {
                /* Fill waveform through to future buffer with flatline */
                double fill = (Length * _forwardBuffer) - Last (Points).X;
                
                // Interpolate HR Interval (.75 - 5 seconds) to a resolution coefficient of 1 - 10
                // w/ default resolution of 10ms: @ HR 60 bpm, resolve @ 10ms, @ ~12 bpm, resolve @ 100ms 
                // Note: high resolution times (e.g. 100ms) cuts into drawing of following concatenation!
                double length = fill > p.GetHRInterval ? fill : p.GetHRInterval;
                double ilerpHRi = Math.Clamp(Math.InverseLerp (.75, 5, length), 0, 1);
                double scaleRes = Math.Lerp(1, 10, ilerpHRi);
                
                Concatenate (Draw.Flat_Line (length, 0d, scaleRes));
            }

            SortPoints ();
        }

        public void Add_Beat__Cardiac_Atrial_Electrical (Physiology? p) {
            if (p is null || Lead is null || !IsECG)
                return;

            p.CardiacRhythm.ECG_Atrial (p, this);

            SortPoints ();
        }

        public void Add_Beat__Cardiac_Ventricular_Electrical (Physiology? p) {
            if (p is null || Lead is null || !IsECG)
                return;

            p.CardiacRhythm.ECG_Ventricular (p, this);

            SortPoints ();
        }

        public void Add_Beat__Cardiac_Atrial_Mechanical (Physiology? p) {
            if (p is null || Lead is null)
                return;

            return;
        }

        public void Add_Beat__Cardiac_Ventricular_Mechanical (Physiology? p) {
            if (p is null || Lead is null)
                return;

            switch (Lead?.Value) {
                default: return;

                case Lead.Values.SPO2:
                    ReplaceAtOver (Draw.SPO2_Rhythm (p, 1d));
                    break;

                case Lead.Values.ABP:
                    if (p.IABPActive)
                        // IABP causes important downward deflections- do not use ReplaceAtOver!
                        Replace (Scale (p, Draw.IABP_ABP_Rhythm (p, 1d)));
                    else if (p.CardiacRhythm.HasVentricularPulse)
                        ReplaceAtOver (Scale (p, Draw.ABP_Rhythm (p, 1d)));
                    break;

                case Lead.Values.CVP:
                    ReplaceAtOver (Draw.CVP_Rhythm (p, 1d));
                    break;

                case Lead.Values.PA:    // Vary PA waveforms based on PA catheter placement
                    if (p.PulmonaryArteryPlacement.Value == PulmonaryArteryRhythms.Values.RightAtrium) {
                        ReplaceAtOver (Scale (p, Draw.CVP_Rhythm (p, 1d)));
                    } else if (p.PulmonaryArteryPlacement.Value == PulmonaryArteryRhythms.Values.RightVentricle)
                        ReplaceAtOver (Scale (p, Draw.RV_Rhythm (p, 1d)));
                    else if (p.PulmonaryArteryPlacement.Value == PulmonaryArteryRhythms.Values.PulmonaryArtery)
                        ReplaceAtOver (Scale (p, Draw.PA_Rhythm (p, 1d)));
                    else if (p.PulmonaryArteryPlacement.Value == PulmonaryArteryRhythms.Values.PulmonaryCapillaryWedge)
                        ReplaceAtOver (Scale (p, Draw.PCW_Rhythm (p, 1d)));
                    break;

                case Lead.Values.ICP:
                    ReplaceAtOver (Draw.ICP_Rhythm (p, .3d));
                    break;
            }

            SortPoints ();
        }

        public void Add_Beat__IABP_Balloon (Physiology? p) {
            if (p is null || Lead is null)
                return;

            if (p.IABPActive) {
                switch (Lead?.Value) {
                    default: return;

                    case Lead.Values.IABP:
                        if (p.CardiacRhythm.HasVentricularWaveform && p.IABPTrigger == Physiology.IABPTriggers.ECG) {
                            /* ECG Trigger works only if ventricular ECG waveform */
                            // IABP causes important downward deflections- do not use ReplaceAtOver!
                            Replace (Draw.IABP_Balloon_Rhythm (p, 1d));
                        } else if (p.CardiacRhythm.HasVentricularPulse && p.IABPTrigger == Physiology.IABPTriggers.Pressure) {
                            /* Pressure Trigger works only if ventricular pressure impulse */
                            // IABP causes important downward deflections- do not use ReplaceAtOver!
                            Replace (Draw.IABP_Balloon_Rhythm (p, 1d));
                        }
                        break;

                    case Lead.Values.ABP:
                        if (!p.CardiacRhythm.HasVentricularPulse) {
                            // IABP causes important downward deflections- do not use ReplaceAtOver!
                            Replace (Scale (p, Draw.IABP_ABP_Rhythm (p, 1d)));
                        }
                        break;
                }

                SortPoints ();
            }
        }

        public void Add_Beat__Cardiac_Defibrillation (Physiology? p) {
            if (p is null || Lead is null)
                return;

            if (!IsECG)
                return;

            Replace (Draw.ECG_Defibrillation (p, Lead));

            SortPoints ();
        }

        public void Add_Beat__Cardiac_Pacemaker (Physiology? p) {
            if (p is null || Lead is null)
                return;

            if (!IsECG)
                return;

            lock (LockEvents) {
                Events?.Add (new Event (Length * _forwardBuffer, Event.Types.Pacer));
            }

            SortEvents ();
        }
        
        public void Add_Beat__Defib_Sync (Physiology? p) {
            if (p is null || Lead is null)
                return;

            if (!IsECG)
                return;
            
            lock (LockEvents) {
                Events?.Add (new Event ((Length * _forwardBuffer) + (p.QRSInterval / 2), Event.Types.Sync));
            }

            SortEvents ();
        }

        public void Add_Breath__Respiratory_Baseline (Physiology? p) {
            if (p is null || Lead is null || !IsRespiratory)
                return;

            SetForwardBuffer (p);
            TrimPoints ();

            /* Fill waveform through to future buffer with flatline */
            double fill = (Length * _forwardBuffer) - Last (Points).X;
            Concatenate (Draw.Flat_Line (fill > (double)p.GetRRInterval ? fill : (double)p.GetRRInterval, 0d, ResolutionRespiratory));

            SortPoints ();
        }

        public void Add_Breath__Respiratory_Inspiration (Physiology? p) {
            if (p is null || Lead is null)
                return;

            switch (Lead?.Value) {
                default: return;
                case Lead.Values.RR: Replace (Draw.RR_Rhythm (p, true, ResolutionRespiratory)); break;
                case Lead.Values.ETCO2: break;    // End-tidal waveform is only present on expiration!! Is flatline on inspiration.
                
                case Lead.Values.IAP:
                    ReplaceAtOver (Draw.IAP_Rhythm (true, p, 1d));
                    break;
            }

            SortPoints ();
        }

        public void Add_Breath__Respiratory_Expiration (Physiology? p) {
            if (p is null || Lead is null)
                return;

            switch (Lead?.Value) {
                default: break;
                case Lead.Values.RR: Replace (Draw.RR_Rhythm (p, false, ResolutionRespiratory)); break;
                case Lead.Values.ETCO2: Replace (Draw.ETCO2_Rhythm (p)); break;
                
                case Lead.Values.IAP:
                    Replace (Draw.IAP_Rhythm (false, p, -1d));
                    break;
            }

            SortPoints ();
        }

        public void Add_Beat__Obstetric_Baseline (Physiology? p) {
            /* Only TOCO needs to be drawn at baseline, in DeviceEFM */
            if (p is null || Lead is null || !IsObstetric)
                return;

            SetForwardBuffer (p);
            TrimPoints ();

            /* Fill waveform through to future buffer with flatline */
            double fill = (Length * _forwardBuffer) - Last (Points).X;

            switch (Lead.Value) {
                default:
                case Lead.Values.FHR:
                    break;

                case Lead.Values.Toco:
                    Concatenate (Draw.Flat_Line (fill,
                        Math.Clamp (Math.InverseLerp (DefaultScaleMinToco, DefaultScaleMaxToco, p.ObstetricUterineRestingTone)),
                         ResolutionObstetric));
                    break;
            }

            SortPoints ();
        }

        public void Add_Beat__Obstetric_Fetal_Baseline (Physiology? p) {
            /* Only FHR needs to be drawn at baseline, in DeviceEFM */
            if (p is null || Lead is null || !IsObstetric || Lead.Value != Lead.Values.FHR)
                return;

            SetForwardBuffer (p);
            TrimPoints ();

            /* Fill waveform through to future buffer with flatline */
            double fill = (Length * _forwardBuffer) - Last (Points).X;

            // Calculate fetal heart rate variability in amplitude, then draw fetal heart rate line for next period of time
            Replace (Draw.FHR_Rhythm (p));

            SortPoints ();
        }

        public void Add_Beat__Obstetric_Contraction_Start (Physiology? p) {
            /* Only TOCO needs to be drawn on ContractionStart, in DeviceEFM */
            if (p is null || Lead is null || Lead.Value != Lead.Values.Toco)
                return;

            Replace (Draw.TOCO_Rhythm (p));

            SortPoints ();
        }
    }
}