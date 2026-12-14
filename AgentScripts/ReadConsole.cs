// Run with --internals. Prints every Console entry, including those logged before the Pipeline session.
using System.Text;
using UnityEditor;
var sb = new StringBuilder();
int n = LogEntries.StartGettingEntries();
var e = new LogEntry();
for (int i = 0; i < n; i++) { LogEntries.GetEntryInternal(i, e); sb.AppendLine($"[{e.mode}] {e.message.Split('\n')[0]} | {e.file}:{e.line}"); }
LogEntries.EndGettingEntries();
return sb.ToString();
