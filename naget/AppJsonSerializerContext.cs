using naget.Models;
using naget.Models.BrowserHistory;
using naget.Models.Config;
using naget.Models.SearchEngine;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace naget;

[JsonSerializable(typeof(ConfigBaseClass))]
[JsonSerializable(typeof(SearchEngineList))]
[JsonSerializable(typeof(List<BrowserHistoryEntry>))]
[JsonSerializable(typeof(List<LibraryInfo>))]
[JsonSerializable(typeof(Dictionary<string, string>))]
[JsonSerializable(typeof(string))]
internal sealed partial class AppJsonSerializerContext : JsonSerializerContext
{
}
