using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Buildings;

namespace MoreClocks.RadioactiveClock
{
	public class RadioactiveClockBuilding : Building
	{
		public RadioactiveClockBuilding()
			: base() 
		{
			this.buildingType.Value = "Radioactive Clock";
		}
	}
}
