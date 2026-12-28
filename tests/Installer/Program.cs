using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenRA;
using OpenRA.Mods.Common;

// Run from the repository root. Exercise the real installer data types without game data.
var data = MiniYaml.FromFile("mods/yr-content/mod.yaml").Single(n => n.Key == "ModContent");
var content = FieldLoader.Load<ModContent>(data.Value);
if (content.Mod != "yr" || !content.Packages.Values.Any(p => p.Required) || content.Sources.Length != 5)
	throw new InvalidDataException("Incomplete YR installer manifest.");

var sources = new Dictionary<string, ModContent.ModSource>();
foreach (var path in content.Sources)
	foreach (var node in MiniYaml.FromFile("mods/" + path.Replace('|', '/')))
	{
		var source = new ModContent.ModSource(node.Value);
		if (source.Type == null || source.Install.IsDefaultOrEmpty)
			throw new InvalidDataException($"Incomplete source {node.Key}");
		sources.Add(node.Key, source);
	}

foreach (var package in content.Packages.Values)
	foreach (var id in package.Sources)
		if (!sources.TryGetValue(id, out var source) || !source.Install.Any(n =>
			n.Value.NodeWithKeyOrDefault("Name")?.Value.Value == package.Identifier &&
			n.Value.NodeWithKey("Actions").Value.Nodes.Length > 0))
			throw new InvalidDataException($"Missing {package.Identifier} install actions for {id}");

Console.WriteLine($"Validated {content.Packages.Count} packages and {sources.Count} sources.");
