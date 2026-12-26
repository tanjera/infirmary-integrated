/* Pacemakers.cs
 * Infirmary Integrated
 * By Ibi Keller (Tanjera), (c) 2017-2026
 */

using System;

namespace II {
    public class IPPMModes {
        public Values Value;

        public IPPMModes (Values v) {
            Value = v;
        }

        public IPPMModes () {
            Value = Values.Off;
        }

        public enum Values {
            Off, Atrial, Ventricular, Dual
        }

        public static string LookupString (Values value) {
            switch (value) {
                default: 
                case Values.Off: return "PE:PacerModeOff";
                case Values.Atrial: return "PE:PacerModeAtrial";
                case Values.Ventricular: return "PE:PacerModeVentricular";
                case Values.Dual: return "PE:PacerModeDual";
            }
        }
    }
    
    public class IPPMResponseModes {
        public Values Value;

        public IPPMResponseModes (Values v) {
            Value = v;
        }

        public IPPMResponseModes () {
            Value = Values.Off;
        }

        public enum Values {
            Off, Inhibited, Dual
        }

        public static string LookupString (Values value) {
            switch (value) {
                default: 
                case Values.Off: return "PE:PacerModeOff";
                case Values.Inhibited: return "PE:PacerResponseInhibited";
                case Values.Dual: return "PE:PacerResponseDual";
            }
        }
    }
}