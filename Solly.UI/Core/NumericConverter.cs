namespace Solly.UI.Core;

/// <summary>Conversions between a generic numeric TValue (int, long, double, decimal…, nullable or not) and decimal/double.</summary>
internal static class NumericConverter
{
    public static decimal? ToDecimal<TValue>(TValue? value) => value switch
    {
        null      => null,
        int i     => i,
        long l    => l,
        short s   => s,
        byte b    => b,
        decimal m => m,
        double d when double.IsFinite(d) => (decimal)d,
        float f when float.IsFinite(f)   => (decimal)f,
        _         => null
    };

    public static double ToDouble<TValue>(TValue? value) => value switch
    {
        null      => 0,
        int i     => i,
        long l    => l,
        short s   => s,
        byte b    => b,
        decimal m => (double)m,
        double d  => d,
        float f   => f,
        _         => 0
    };

    public static TValue FromDecimal<TValue>(decimal value)
    {
        var type = Nullable.GetUnderlyingType(typeof(TValue)) ?? typeof(TValue);
        object boxed = Type.GetTypeCode(type) switch
        {
            TypeCode.Int32   => (int)Math.Round(value),
            TypeCode.Int64   => (long)Math.Round(value),
            TypeCode.Int16   => (short)Math.Round(value),
            TypeCode.Byte    => (byte)Math.Round(value),
            TypeCode.Double  => (double)value,
            TypeCode.Single  => (float)value,
            TypeCode.Decimal => value,
            _ => throw new NotSupportedException($"{typeof(TValue)} is not a supported numeric type.")
        };
        return (TValue)boxed;
    }

    public static TValue FromDouble<TValue>(double value) => FromDecimal<TValue>((decimal)value);
}
