using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using EPiServer.Core;
using EPiServer.Framework.Modules;
using EPiServer.ServiceLocation;
using EPiServer.Shell;
using Newtonsoft.Json;

namespace AdvancedTaskManager.Infrastructure.Helpers
{
    public static class Extensions
    {
        public static IEnumerable<DateTime> GetDaysInRange(this DateTime startDate, DateTime endDate)
        {
            if (endDate < startDate)
                return Enumerable.Empty<DateTime>();

            return Enumerable.Range(0, 1 + endDate.Subtract(startDate).Days)
                .Select(offset => startDate.AddDays(offset))
                .ToArray();
        }

        public static int CountDaysInRange(this DateTime startDate, DateTime endDate)
        {
            var dates = startDate.GetDaysInRange(endDate);
            return dates.Count();
        }

        public static T? ToObject<T>(this string value) where T : class
        {
            if (string.IsNullOrEmpty(value))
                return default;
            // The target type is always known, so type names embedded in the JSON are never honoured.
            return JsonConvert.DeserializeObject<T>(value, new JsonSerializerSettings
            {
                TypeNameHandling = TypeNameHandling.None
            });
        }

        public static string GetEditUrl(this ContentReference contentLink)
        {
            var resolver = ServiceLocator.Current.GetInstance<IModuleResourceResolver>();
            return $"{resolver.ResolvePath("CMS", null)}#context=epi.cms.contentdata:///{contentLink}";
        }

        public static string GetEditUrl(this ContentReference contentLink, string language)
        {
            var resolver = ServiceLocator.Current.GetInstance<IModuleResourceResolver>();
            return $"{resolver.ResolvePath("CMS", null).TrimEnd('/')}/?language={language}#context=epi.cms.contentdata:///{contentLink}";
        }

        public static string? TryGetValidDateFormat(string customFormat)
        {
            if (string.IsNullOrEmpty(customFormat))
                return null;

            try
            {
                // Format a date with the custom format and make sure it can be read back with the same format.
                var formatted = DateTime.UtcNow.ToString(customFormat, CultureInfo.InvariantCulture);

                return DateTime.TryParseExact(formatted, customFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out _)
                    ? customFormat
                    : null;
            }
            catch (FormatException)
            {
                return null;
            }
        }

        public static string GetApplicationVersion()
        {
            var assembly = Assembly.GetAssembly(typeof(Extensions));
            var assemblyName = assembly?.GetName();

            var version = $"{assemblyName?.Version}";

            return !string.IsNullOrEmpty(version) ? "v" + version : string.Empty;
        }

        public static string AdvancedTaskControllerActionPathsToResource => PathsToResource("AdvancedTask");

        public static string ContainerControllerActionPathsToResource => PathsToResource("container");

        private static string PathsToResource(string moduleRelativeResourcePath)
        {
            var assembly = Assembly.GetAssembly(typeof(Extensions));
            return Paths.ToResource(assembly, moduleRelativeResourcePath);
        }
    }
}
