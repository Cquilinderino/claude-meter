using System;
using System.IO;
using System.Globalization;

static class FakeClaude
{
    static void Main()
    {
        string folder = AppDomain.CurrentDomain.BaseDirectory;
        string[] numbers = File.ReadAllText(Path.Combine(folder, "usage.txt")).Trim().Split(' ');
        if (numbers.Length < 3) return;
        string asked = Console.In.ReadLine();
        if (asked == null || !asked.Contains("get_usage")) return;
        string session = DateTime.UtcNow.AddMinutes(double.Parse(numbers[2], CultureInfo.InvariantCulture)).ToString("o");
        string week = DateTime.UtcNow.AddHours(110).ToString("o");
        Console.Out.WriteLine("{\"type\":\"control_response\",\"response\":{\"subtype\":\"success\",\"request_id\":\"meter\",\"response\":{\"subscription_type\":\"pro\",\"rate_limits_available\":true,\"rate_limits\":{"
            + "\"five_hour\":{\"utilization\":" + numbers[0] + ",\"resets_at\":\"" + session + "\"},"
            + "\"seven_day\":{\"utilization\":" + numbers[1] + ",\"resets_at\":\"" + week + "\"}},\"behaviors\":null}}}");
        Console.Out.Flush();
        Console.In.ReadToEnd();
    }
}
