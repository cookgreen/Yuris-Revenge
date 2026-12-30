using System;
using OpenRA.Graphics;

namespace OpenRA.Mods.YR.UtilityCommands
{
	// OpenRA's missing-sprites check loads reservations but does not resolve frame ranges.
	public sealed class CheckSequences : IUtilityCommand
	{
		string IUtilityCommand.Name => "--yr-check-sequences";
		bool IUtilityCommand.ValidateArguments(string[] args) => args.Length <= 2;

		[Desc("[TILESET]", "Resolve YR sprite and shadow frames using locally installed game content.")]
		void IUtilityCommand.Run(Utility utility, string[] args)
		{
			var data = Game.ModData = utility.ModData;
			foreach (var package in data.ModFiles.MountedPackages)
				foreach (var file in package.Contents)
					Console.WriteLine($"FILE {file}");
			if (args.Length == 2 && !data.DefaultTerrainInfo.ContainsKey(args[1]))
			{
				Console.Error.WriteLine($"Unknown tileset {args[1]}.");
				Environment.ExitCode = 1;
				return;
			}

			foreach (var tileset in data.DefaultTerrainInfo.Keys)
			{
				if (args.Length == 2 && args[1] != tileset)
					continue;

				var errors = 0;
				var count = 0;
				using var set = new SequenceSet(data.DefaultFileSystem, data, tileset, null);
				set.SpriteCache.LoadReservations(data);
				foreach (var (filename, location) in set.SpriteCache.MissingFiles)
				{
					Console.Error.WriteLine($"{tileset} {location} missing {filename}");
					errors++;
				}

				foreach (var image in set.Images)
				{
					foreach (var name in set.Sequences(image))
					{
						try
						{
							set.GetSequence(image, name).ResolveSprites(set.SpriteCache);
							count++;
						}
						catch (Exception ex)
						{
							Console.Error.WriteLine($"{tileset} {image}.{name} {ex.Message}");
							errors++;
						}
					}
				}

				Console.WriteLine($"{tileset} resolved {count} sequences with {errors} errors.");
				if (errors != 0)
					Environment.ExitCode = 1;
			}
		}
	}
}
