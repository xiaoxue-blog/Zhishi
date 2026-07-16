using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Zhishi.Core.Models;

namespace Zhishi.Core.Interfaces;

public interface IHolidayService
{
    Task<Dictionary<string, HolidayInfo>> GetHolidaysAsync(int year);
    HolidayInfo? GetHoliday(DateTime date);
}
