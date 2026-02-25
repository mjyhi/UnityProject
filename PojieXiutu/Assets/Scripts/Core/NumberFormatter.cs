using System;

public static class NumberFormatter
{
    private readonly struct Unit
    {
        public Unit(double value, string suffix)
        {
            Value = value;
            Suffix = suffix;
        }

        public double Value { get; }
        public string Suffix { get; }
    }

    private static readonly Unit[] Units =
    {
        new Unit(1e16, "沟"),
        new Unit(1e12, "兆"),
        new Unit(1e8, "亿"),
        new Unit(1e6, "M"),
        new Unit(1e3, "K"),
    };

    public static string FormatShort(double value, int decimals = 1)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
        {
            return "0";
        }

        var sign = value < 0 ? "-" : "";
        var abs = Math.Abs(value);

        foreach (var unit in Units)
        {
            if (abs >= unit.Value)
            {
                var scaled = abs / unit.Value;
                return sign + FormatValue(scaled, decimals) + unit.Suffix;
            }
        }

        return sign + FormatValue(abs, decimals);
    }

    private static string FormatValue(double value, int decimals)
    {
        if (decimals <= 0)
        {
            return Math.Round(value).ToString("0");
        }

        if (decimals == 1)
        {
            return value.ToString("0.#");
        }

        return value.ToString("0." + new string('#', decimals));
    }
}
