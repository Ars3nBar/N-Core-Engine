using System;
using System.Collections.Generic;
using Raylib_cs;

namespace NCoreEngine.Core
{
    public enum LogLevel
    {
        Info,
        Warning,
        Error
    }

    public record LogEntry(string Time, LogLevel Level, string Message);

    public static class ConsoleLogger
    {
        public static List<LogEntry> Entries { get; } = new();

        public static void Log(string message) => Add(LogLevel.Info, message);
        public static void Warn(string message) => Add(LogLevel.Warning, message);
        public static void Error(string message) => Add(LogLevel.Error, message);

        private static void Add(LogLevel level, string msg)
        {
            Entries.Add(new LogEntry(DateTime.Now.ToString("HH:mm:ss"), level, msg));
            if (Entries.Count > 120) Entries.RemoveAt(0);
        }

        public static void Clear() => Entries.Clear();

        public static Color GetLevelColor(LogLevel level) => level switch
        {
            LogLevel.Warning => EngineTheme.Amber,
            LogLevel.Error => EngineTheme.Danger,
            _ => EngineTheme.TextMuted
        };
    }
}
