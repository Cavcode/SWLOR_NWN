using System.Collections.Generic;
using SWLOR.Game.Server.Service.CraftService;
using SWLOR.Game.Server.Service.PerkService;
using SWLOR.Game.Server.Service.SkillService;

namespace SWLOR.Game.Server.Feature.RecipeDefinition.EngineeringRecipeDefinition
{
    public class SpeederRecipes : IRecipeListDefinition
    {
        private readonly RecipeBuilder _builder = new();

        public Dictionary<RecipeType, RecipeDetail> BuildRecipes()
        {
            Tier1();
            Tier2();
            Tier3();
            Tier4();
            Tier5();

            return _builder.Build();
        }

        private void Tier1()
        {
            // Magnetic Airmaster 9000
            _builder.Create(RecipeType.MagneticAirmaster9000, SkillType.Engineering)
                .Category(RecipeCategoryType.Speeder)
                .Resref("speeder_ma9000")
                .Level(10)
                .Quantity(1)
                .RequirementPerk(PerkType.SpeederBlueprints, 1)
                .Component("ref_tilarium", 2)
                .Component("aluminum", 1)
                .Component("fiberp_ruined", 1)
                .Component("elec_ruined", 1);
        }

        private void Tier2()
        {
            // Dravlaafbus Mk VIII
            _builder.Create(RecipeType.DravlaafbusMkVIII, SkillType.Engineering)
                .Category(RecipeCategoryType.Speeder)
                .Resref("speeder_dravbus")
                .Level(20)
                .Quantity(1)
                .RequirementPerk(PerkType.SpeederBlueprints, 2)
                .Component("ref_currian", 2)
                .Component("steel", 1)
                .Component("fiberp_flawed", 1)
                .Component("elec_flawed", 1);
        }

        private void Tier3()
        {
            // Shaasicbus
            _builder.Create(RecipeType.Shaasicbus, SkillType.Engineering)
                .Category(RecipeCategoryType.Speeder)
                .Resref("speeder_shassic")
                .Level(30)
                .Quantity(1)
                .RequirementPerk(PerkType.SpeederBlueprints, 3)
                .Component("ref_idailia", 2)
                .Component("obsidian", 1)
                .Component("fiberp_good", 1)
                .Component("elec_good", 1);
        }

        private void Tier4()
        {
            // Bloubletrain
            _builder.Create(RecipeType.Bloubletrain, SkillType.Engineering)
                .Category(RecipeCategoryType.Speeder)
                .Resref("speeder_blouble")
                .Level(40)
                .Quantity(1)
                .RequirementPerk(PerkType.SpeederBlueprints, 4)
                .Component("ref_barinium", 2)
                .Component("crystal", 1)
                .Component("fiberp_imperfect", 1)
                .Component("elec_imperfect", 1);
        }

        private void Tier5()
        {
            // The Aegis
            _builder.Create(RecipeType.TheAegis, SkillType.Engineering)
                .Category(RecipeCategoryType.Speeder)
                .Resref("speeder_aegis")
                .Level(50)
                .Quantity(1)
                .RequirementPerk(PerkType.SpeederBlueprints, 5)
                .Component("ref_gostian", 2)
                .Component("diamond", 5)
                .Component("fiberp_high", 1)
                .Component("elec_high", 1);
        }
    }
}
