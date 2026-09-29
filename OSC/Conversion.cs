using BuildSoft.OscCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace SaveOSC.OSC
{
    internal class OSC_Conversion
    {
        public static object ValueConvert(OscMessageValues value) {
            object? ConvertedValue = value.GetTypeTag(0) switch
            {
                TypeTag.Float32 => value.ReadFloatElement(0),
                TypeTag.Int32 => value.ReadIntElement(0),
                TypeTag.String => value.ReadStringElement(0),
                TypeTag.True => true,
                TypeTag.False => false,
                _ => 0

            };
            return ConvertedValue;
        }


    }
}
