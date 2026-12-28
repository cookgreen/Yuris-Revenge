#region Copyright & License Information
/*
 * Copyright 2007-2020 The OpenRA Developers (see AUTHORS)
 * This file is part of OpenRA, which is free software. It is made
 * available to you under the terms of the GNU General Public License
 * as published by the Free Software Foundation, either version 3 of
 * the License, or (at your option) any later version. For more
 * information, see COPYING.
 */
#endregion

using System.Collections.Generic;
using System.Linq;
using OpenRA.Graphics;
using OpenRA.Mods.Common.Graphics;

namespace OpenRA.Mods.RA2.Graphics
{
	public class ExtendedTilesetSpecificSpriteSequenceLoader : DefaultSpriteSequenceLoader
	{
		public readonly string DefaultSpriteExtension = ".shp";
		public readonly Dictionary<string, string> TilesetExtensions = new Dictionary<string, string>();
		public readonly Dictionary<string, string> TilesetCodes = new Dictionary<string, string>();
		public readonly Dictionary<string, string> TilesetSuffixes = new Dictionary<string, string>();

		public ExtendedTilesetSpecificSpriteSequenceLoader(ModData modData)
			: base(modData)
		{
			var metadata = modData.Manifest.Get<SpriteSequenceFormat>().Metadata;
			MiniYaml yaml;

			if (metadata.TryGetValue("DefaultSpriteExtension", out yaml))
				DefaultSpriteExtension = yaml.Value;

			if (metadata.TryGetValue("TilesetExtensions", out yaml))
				TilesetExtensions = yaml.ToDictionary(kv => kv.Value);

			if (metadata.TryGetValue("TilesetCodes", out yaml))
				TilesetCodes = yaml.ToDictionary(kv => kv.Value);

			if (metadata.TryGetValue("TilesetSuffixes", out yaml))
				TilesetSuffixes = yaml.ToDictionary(kv => kv.Value);
		}

		public override ISpriteSequence CreateSequence(ModData modData, string tileset, SpriteCache cache,
			string image, string sequence, MiniYaml data, MiniYaml defaults)
		{
			return new ExtendedTilesetSpecificSpriteSequence(cache, this, image, sequence, data, defaults);
		}
	}

	public class ExtendedTilesetSpecificSpriteSequence : DefaultSpriteSequence
	{
		public ExtendedTilesetSpecificSpriteSequence(SpriteCache cache, ISpriteSequenceLoader loader,
			string image, string sequence, MiniYaml data, MiniYaml defaults)
			: base(cache, loader, image, sequence, data, defaults) { }

		protected override IEnumerable<ReservationInfo> ParseFilenames(ModData modData, string tileset, int[] frames, MiniYaml data, MiniYaml defaults)
		{
			foreach (var item in base.ParseFilenames(modData, tileset, frames, data, defaults))
				yield return Resolve(item, tileset, data, defaults);
		}

		protected override IEnumerable<ReservationInfo> ParseCombineFilenames(ModData modData, string tileset, int[] frames, MiniYaml data)
		{
			foreach (var item in base.ParseCombineFilenames(modData, tileset, frames, data))
				yield return Resolve(item, tileset, data, null);
		}

		ReservationInfo Resolve(ReservationInfo item, string tileset, MiniYaml data, MiniYaml defaults)
		{
			var loader = (ExtendedTilesetSpecificSpriteSequenceLoader)Loader;
			var overrides = data.NodeWithKeyOrDefault("TilesetOverrides") ?? defaults?.NodeWithKeyOrDefault("TilesetOverrides");
			var id = overrides?.Value.NodeWithKeyOrDefault(tileset)?.Value.Value ?? tileset;
			var name = item.Filename ?? data.Value ?? defaults?.Value ?? image;
			if (LoadField("UseTilesetCode", false, data, defaults) && loader.TilesetCodes.TryGetValue(id, out var code))
				name = name.Substring(0, 1) + code + name.Substring(2);

			if (LoadField("UseTilesetSuffix", false, data, defaults) && loader.TilesetSuffixes.TryGetValue(id, out var suffix))
				name += suffix;

			if (LoadField("AddExtension", item.Filename == null, data, defaults))
				name += LoadField("UseTilesetExtension", false, data, defaults) && loader.TilesetExtensions.TryGetValue(id, out var ext)
					? ext : loader.DefaultSpriteExtension;

			return new ReservationInfo(name, item.LoadFrames, item.Frames, item.Location);
		}
	}
}
