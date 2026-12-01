using DevicesApp.Models;

namespace DevicesApp.Services;

public static class DeviceFilterService
{
    // Custom delegate — declares the signature "takes Device, returns bool"
    public delegate bool DeviceFilter(Device device);

    // Applies any number of filters using Func<> + params
    public static List<Device> ApplyFilters(
        IEnumerable<Device> source,
        params Func<Device, bool>[] filters)
    {
        if (filters == null || filters.Length == 0)
        {
            return source.ToList();
        }

        return source.Where(d =>
        {
            foreach (var filter in filters)
            {
                if (!filter(d)) return false;
            }
            return true;
        }).ToList();
    }

    // Uses the custom delegate type
    public static List<Device> Apply(
        IEnumerable<Device> source,
        DeviceFilter filter)
    {
        return source.Where(d => filter(d)).ToList();
    }
}