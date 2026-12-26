using System;
using System.Linq;
using GeceHatti.Core;
public static partial class Program
{
    static int _fail, _ok;
    public static void Check(bool ok, string what) { if (ok) _ok++; else _fail++; Console.WriteLine((ok ? "  ok   " : "  FAIL ") + what); }
    public static int Main(string[] a)
    {
        string cmd = a.Length > 0 ? a[0] : "test";
        if (cmd == "test" || cmd == "drive") Driving();
        if (cmd == "test" || cmd == "city") CityChecks();
        if (cmd == "test" || cmd == "race") Race();
        if (cmd == "test" || cmd == "traffic") Traffic();
        if (cmd == "test" || cmd == "rules") Rules();
        if (cmd == "test" || cmd == "police") Police();
        Console.WriteLine($"{_ok} passed, {_fail} failed"); return _fail == 0 ? 0 : 1;
    }
}
