using System.Collections.Generic;
using SWLOR.Game.Server.Service.CraftService;
using SWLOR.Game.Server.Service.SkillService;

namespace SWLOR.Game.Server.Feature.RecipeDefinition.EngineeringRecipeDefinition;

public class SpeederUpgradeKitRecipes : IRecipeListDefinition
{
    public Dictionary<RecipeType, RecipeDetail> BuildRecipes()
    {
        var builder = new RecipeBuilder();
        builder.Create(RecipeType.SpeederUpgradeKit2, SkillType.Engineering)
            .Category(RecipeCategoryType.Electronics).Resref("speeder_upg2").Level(18).Quantity(1)
            .Component("elec_flawed", 4).Component("fiberp_flawed", 2).Component("ref_scordspar", 3)
            .CircuitParameters(overloadLine: 6, loadBoostPercent: 11, assemblySharePercent: 45);
        builder.Create(RecipeType.SpeederUpgradeKit3, SkillType.Engineering)
            .Category(RecipeCategoryType.Electronics).Resref("speeder_upg3").Level(28).Quantity(1)
            .Component("elec_good", 4).Component("fiberp_good", 2).Component("ref_plagionite", 3)
            .CircuitParameters(overloadLine: 7, loadBoostPercent: 10, assemblySharePercent: 42);
        builder.Create(RecipeType.SpeederUpgradeKit4, SkillType.Engineering)
            .Category(RecipeCategoryType.Electronics).Resref("speeder_upg4").Level(38).Quantity(1)
            .Component("elec_imperfect", 4).Component("fiberp_imperfect", 2).Component("ref_keromber", 3)
            .CircuitParameters(overloadLine: 7, loadBoostPercent: 10, assemblySharePercent: 42);
        builder.Create(RecipeType.SpeederUpgradeKit5, SkillType.Engineering)
            .Category(RecipeCategoryType.Electronics).Resref("speeder_upg5").Level(48).Quantity(1)
            .Component("elec_high", 4).Component("fiberp_high", 2).Component("ref_jasioclase", 3)
            .CircuitParameters(overloadLine: 8, loadBoostPercent: 9, assemblySharePercent: 46);
        return builder.Build();
    }
}
