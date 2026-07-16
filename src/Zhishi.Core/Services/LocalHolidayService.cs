using System;
using System.Collections.Generic;

namespace Zhishi.Core.Services;

/// <summary>
/// Provides holiday names from a fixed local definition list.
/// Covers solar calendar holidays, lunar calendar holidays, and floating holidays.
/// </summary>
public static class LocalHolidayService
{
    // Solar calendar holidays (fixed month/day)
    private static readonly Dictionary<(int Month, int Day), string> SolarHolidays = new()
    {
        [(1, 1)]  = "元旦",
        [(2, 14)] = "情人节",
        [(3, 8)]  = "妇女节",
        [(3, 12)] = "植树节",
        [(4, 1)]  = "愚人节",
        [(4, 5)]  = "清明节",
        [(5, 1)]  = "劳动节",
        [(6, 1)]  = "儿童节",
        [(7, 1)]  = "建党节",
        [(8, 1)]  = "建军节",
        [(9, 10)] = "教师节",
        [(10, 1)] = "国庆节",
        [(10, 31)] = "万圣节",
        [(11, 11)] = "光棍节",
        [(12, 24)] = "平安夜",
        [(12, 25)] = "圣诞节",
        [(12, 31)] = "跨年夜",
    };

    // Lunar calendar holidays (lunar month/day → name)
    private static readonly Dictionary<string, string> LunarHolidays = new()
    {
        ["正月初一"] = "春节",
        ["正月十五"] = "元宵节",
        ["二月初二"] = "龙抬头",
        ["五月初五"] = "端午节",
        ["七月初七"] = "七夕节",
        ["七月十五"] = "中元节",
        ["八月十五"] = "中秋节",
        ["九月初九"] = "重阳节",
        ["腊月初八"] = "腊八节",
        ["腊月廿三"] = "北方小年",
        ["腊月廿四"] = "南方小年",
    };

    /// <summary>Returns the holiday name for a given date, or null if not a defined holiday.</summary>
    public static string? GetHolidayName(DateTime date)
    {
        // 1. Solar calendar holidays
        if (SolarHolidays.TryGetValue((date.Month, date.Day), out var solarName))
            return solarName;

        // 2. Floating holidays
        var floatingName = GetFloatingHoliday(date);
        if (floatingName != null)
            return floatingName;

        // 3. Lunar calendar holidays
        var lunarDate = LunarCalendarService.GetLunarDateString(date);
        if (!string.IsNullOrEmpty(lunarDate))
        {
            if (LunarHolidays.TryGetValue(lunarDate, out var lunarName))
                return lunarName;

            // 除夕: last day of the 12th lunar month
            // Check if tomorrow is 正月初一
            if (lunarDate.StartsWith("腊月"))
            {
                var tomorrowLunar = LunarCalendarService.GetLunarDateString(date.AddDays(1));
                if (tomorrowLunar == "正月初一")
                    return "除夕";
            }
        }

        return null;
    }

    private static string? GetFloatingHoliday(DateTime date)
    {
        // 母亲节: second Sunday of May
        if (date.Month == 5 && date.DayOfWeek == DayOfWeek.Sunday)
        {
            var secondSunday = GetNthDayOfWeek(date.Year, 5, DayOfWeek.Sunday, 2);
            if (date.Day == secondSunday)
                return "母亲节";
        }

        // 父亲节: third Sunday of June
        if (date.Month == 6 && date.DayOfWeek == DayOfWeek.Sunday)
        {
            var thirdSunday = GetNthDayOfWeek(date.Year, 6, DayOfWeek.Sunday, 3);
            if (date.Day == thirdSunday)
                return "父亲节";
        }

        return null;
    }

    /// <summary>Returns the day-of-month for the Nth occurrence of a given weekday in a month.</summary>
    private static int GetNthDayOfWeek(int year, int month, DayOfWeek dayOfWeek, int n)
    {
        var first = new DateTime(year, month, 1);
        int offset = ((int)dayOfWeek - (int)first.DayOfWeek + 7) % 7;
        return 1 + offset + (n - 1) * 7;
    }
}
