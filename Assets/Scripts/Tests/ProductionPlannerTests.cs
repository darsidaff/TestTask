using System.Collections.Generic;
using NUnit.Framework;


namespace FactorySimulator.Tests
{
    [TestFixture]
    public class ProductionPlannerTests
    {
        private ResourceCatalog _resourceCatalog;
        private RecipeCatalog _recipeCatalog;
        private ProductionPlanner _planner;

        [SetUp]
        public void Setup()
        {
            var resources = new List<ResourceData>
            {
                new ResourceData("iron_ore", "Железная руда", true),
                new ResourceData("coal", "Уголь", true),
                new ResourceData("wood", "Дерево", true),
                new ResourceData("iron_ingot", "Железный слиток", false),
                new ResourceData("steel_ingot", "Стальной слиток", false),
                new ResourceData("steel_sword", "Стальной меч", false)
            };
            _resourceCatalog = ResourceCatalog.CreateForTest(resources);

            var recipes = new List<RecipeData>
            {
                new RecipeData("iron_ingot", 1, 1.0f, new List<IngredientRequirement>
                {
                    new IngredientRequirement("iron_ore", 1)
                }),
                new RecipeData("steel_ingot", 3, 2.0f, new List<IngredientRequirement>
                {
                    new IngredientRequirement("iron_ore", 2),
                    new IngredientRequirement("coal", 1)
                }),
                new RecipeData("steel_sword", 1, 5.0f, new List<IngredientRequirement>
                {
                    new IngredientRequirement("steel_ingot", 3),
                    new IngredientRequirement("wood", 1)
                })
            };
            _recipeCatalog = RecipeCatalog.CreateForTest(recipes);

            _planner = new ProductionPlanner(_resourceCatalog, _recipeCatalog);
        }

        [Test]
        public void Plan_SimpleChain_CalculatesCorrectStepsAndDelta()
        {
            var inventory = new Inventory(_resourceCatalog);
            inventory.Add("iron_ore", 5);

            var plan = _planner.Plan("iron_ingot", 2, inventory);

            Assert.IsInstanceOf<SuccessProductionPlan>(plan);
            var successPlan = (SuccessProductionPlan)plan;

            Assert.AreEqual(1, successPlan.Steps.Count);
            Assert.AreEqual(2, successPlan.Steps[0].CraftCount);
            Assert.AreEqual(-2, successPlan.Delta["iron_ore"]);
            Assert.AreEqual(2, successPlan.Delta["iron_ingot"]);
        }

        [Test]
        public void Plan_MultipleLevelsOfDependencies_ResolvesDeepGraph()
        {
            var inventory = new Inventory(_resourceCatalog);
            inventory.Add("iron_ore", 10);
            inventory.Add("coal", 10);
            inventory.Add("wood", 5);

            var plan = _planner.Plan("steel_sword", 1, inventory);

            Assert.IsInstanceOf<SuccessProductionPlan>(plan);
            var successPlan = (SuccessProductionPlan)plan;

            Assert.AreEqual(2, successPlan.Steps.Count);
            Assert.AreEqual("steel_ingot", successPlan.Steps[0].ResourceId);
            Assert.AreEqual("steel_sword", successPlan.Steps[1].ResourceId);
        }

        [Test]
        public void Plan_UsingExistingResources_IgnoresExcessProduction()
        {
            var inventory = new Inventory(_resourceCatalog);
            inventory.Add("steel_ingot", 3);
            inventory.Add("wood", 5);

            var plan = _planner.Plan("steel_sword", 1, inventory);

            Assert.IsInstanceOf<SuccessProductionPlan>(plan);
            var successPlan = (SuccessProductionPlan)plan;

            Assert.AreEqual(1, successPlan.Steps.Count);
            Assert.AreEqual("steel_sword", successPlan.Steps[0].ResourceId);
            Assert.AreEqual(-3, successPlan.Delta["steel_ingot"]);
        }

        [Test]
        public void Plan_RecipeCreatesMultipleUnits_CalculatesSurplusCorrectly()
        {
            var inventory = new Inventory(_resourceCatalog);
            inventory.Add("iron_ore", 10);
            inventory.Add("coal", 10);

            var plan = _planner.Plan("steel_ingot", 2, inventory);

            Assert.IsInstanceOf<SuccessProductionPlan>(plan);
            var successPlan = (SuccessProductionPlan)plan;

            Assert.AreEqual(1, successPlan.Steps[0].CraftCount);
            Assert.AreEqual(3, successPlan.Delta["steel_ingot"]);
        }

        [Test]
        public void Plan_MissingBaseResources_ReturnsMissingPlanWithExactDeficit()
        {
            var inventory = new Inventory(_resourceCatalog);
            inventory.Add("iron_ore", 1);

            var plan = _planner.Plan("iron_ingot", 2, inventory);

            Assert.IsInstanceOf<MissingResourcesProductionPlan>(plan);
            var missingPlan = (MissingResourcesProductionPlan)plan;

            Assert.IsTrue(missingPlan.MissingResources.ContainsKey("iron_ore"));
            Assert.AreEqual(1, missingPlan.MissingResources["iron_ore"]);
        }

        [Test]
        public void Plan_MissingNecessaryRecipe_HandlesConfigurationErrorSafely()
        {
            var brokenRecipes = new List<RecipeData>();
            var brokenRecipeCatalog = RecipeCatalog.CreateForTest(brokenRecipes);
            var badPlanner = new ProductionPlanner(_resourceCatalog, brokenRecipeCatalog);

            var inventory = new Inventory(_resourceCatalog);

            var plan = badPlanner.Plan("iron_ingot", 1, inventory);

            Assert.IsInstanceOf<MissingResourcesProductionPlan>(plan);
        }

        [Test]
        public void Plan_CyclicDependency_DetectsLoopAndReturnsErrorPlan()
        {
            var brokenRecipes = new List<RecipeData>
            {
                new RecipeData("iron_ingot", 1, 1f, new List<IngredientRequirement> { new IngredientRequirement("steel_ingot", 1) }),
                new RecipeData("steel_ingot", 1, 1f, new List<IngredientRequirement> { new IngredientRequirement("iron_ingot", 1) })
            };
            var brokenRecipeCatalog = RecipeCatalog.CreateForTest(brokenRecipes);
            var cyclicPlanner = new ProductionPlanner(_resourceCatalog, brokenRecipeCatalog);

            var inventory = new Inventory(_resourceCatalog);

            var plan = cyclicPlanner.Plan("steel_ingot", 1, inventory);

            Assert.IsInstanceOf<LoopDetectedProductionPlan>(plan);
            Assert.IsFalse(string.IsNullOrEmpty(plan.ErrorMessage));
        }

        [Test]
        public void Plan_RecalculationWithIdenticalInputs_ReturnsIdenticalResults()
        {
            var inventory = new Inventory(_resourceCatalog);
            inventory.Add("iron_ore", 5);

            var plan1 = (SuccessProductionPlan)_planner.Plan("iron_ingot", 2, inventory);
            var plan2 = (SuccessProductionPlan)_planner.Plan("iron_ingot", 2, inventory);

            Assert.AreEqual(plan1.Steps.Count, plan2.Steps.Count);
            Assert.AreEqual(plan1.Steps[0].CraftCount, plan2.Steps[0].CraftCount);
            Assert.AreEqual(plan1.Delta["iron_ore"], plan2.Delta["iron_ore"]);
        }

        [Test]
        public void Plan_FactualInventoryUnchangedAfterPlanning_GuaranteesNoDataLeak()
        {
            var inventory = new Inventory(_resourceCatalog);
            inventory.Add("iron_ore", 10);

            _planner.Plan("iron_ingot", 5, inventory);

            Assert.AreEqual(10, inventory.GetAmount("iron_ore"));
            Assert.AreEqual(0, inventory.GetAmount("iron_ingot"));
        }
    }
}