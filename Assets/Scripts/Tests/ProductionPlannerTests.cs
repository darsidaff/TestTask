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
                new ResourceData("iron_ingot", "Железный слиток", false),
                new ResourceData("steel_ingot", "Стальной слиток", false)
            };
            _resourceCatalog = ResourceCatalog.CreateForTest(resources);

            var recipes = new List<RecipeData>
            {
                new RecipeData("iron_ingot", 1, 1.0f, new List<IngredientRequirement>
                {
                    new IngredientRequirement("iron_ore", 1)
                }),
                new RecipeData("steel_ingot", 1, 2.0f, new List<IngredientRequirement>
                {
                    new IngredientRequirement("iron_ingot", 1),
                    new IngredientRequirement("coal", 2)
                })
            };
            _recipeCatalog = RecipeCatalog.CreateForTest(recipes);

            _planner = new ProductionPlanner(_resourceCatalog, _recipeCatalog);
        }

        [Test]
        public void Plan_EnoughResourcesOnStorage_ReturnsSuccessWithZeroSteps()
        {
            var inventory = new Inventory(_resourceCatalog);

            inventory.Add("iron_ingot", 3);
            inventory.Add("coal", 6);

            var plan = _planner.Plan("steel_ingot", 3, inventory);

            Assert.IsInstanceOf<SuccessProductionPlan>(plan);

            Assert.AreEqual(1, plan.Steps.Count);
            Assert.AreEqual("steel_ingot", plan.Steps[0].ResourceId);
            Assert.AreEqual(3, plan.Steps[0].CraftCount);
        }

        [Test]
        public void Plan_ComplexCraftWithPartialStorage_CalculatesCorrectStepsAndDelta()
        {

            var inventory = new Inventory(_resourceCatalog);
            inventory.Add("iron_ingot", 1);
            inventory.Add("coal", 10);
            inventory.Add("iron_ore", 5);

            var plan = _planner.Plan("steel_ingot", 2, inventory);

            Assert.IsInstanceOf<SuccessProductionPlan>(plan);
            var successPlan = (SuccessProductionPlan)plan;

            Assert.AreEqual(2, successPlan.Steps.Count);

            var firstStep = successPlan.Steps[0];
            var secondStep = successPlan.Steps[1];

            Assert.AreEqual("iron_ingot", firstStep.ResourceId);
            Assert.AreEqual("Железный слиток", firstStep.DisplayName);
            Assert.AreEqual(1, firstStep.CraftCount);

            Assert.AreEqual("steel_ingot", secondStep.ResourceId);
            Assert.AreEqual("Стальной слиток", secondStep.DisplayName);
            Assert.AreEqual(2, secondStep.CraftCount);

            Assert.AreEqual(-1, successPlan.Delta["iron_ore"]);
            Assert.AreEqual(-4, successPlan.Delta["coal"]);
            Assert.AreEqual(-1, successPlan.Delta["iron_ingot"]);
            Assert.AreEqual(2, successPlan.Delta["steel_ingot"]);
        }

        [Test]
        public void Plan_MissingBaseResources_ReturnsMissingResourcesPlan()
        {
            var inventory = new Inventory(_resourceCatalog);

            var plan = _planner.Plan("steel_ingot", 1, inventory);

            Assert.IsInstanceOf<MissingResourcesProductionPlan>(plan);
            Assert.AreEqual(1, plan.MissingResources["iron_ore"]);
            Assert.AreEqual(2, plan.MissingResources["coal"]);
        }

        [Test]
        public void Plan_CyclicDependencyInRecipes_ReturnsLoopDetectedPlan()
        {
            var brokenRecipes = new List<RecipeData>
            {
                new RecipeData("iron_ingot", 1, 1f, new List<IngredientRequirement>
                    { new IngredientRequirement("steel_ingot", 1) }),
                new RecipeData("steel_ingot", 1, 1f, new List<IngredientRequirement>
                    { new IngredientRequirement("iron_ingot", 1) })
            };
            var brokenRecipeCatalog = RecipeCatalog.CreateForTest(brokenRecipes);
            var cyclicPlanner = new ProductionPlanner(_resourceCatalog, brokenRecipeCatalog);

            var inventory = new Inventory(_resourceCatalog);

            var plan = cyclicPlanner.Plan("steel_ingot", 1, inventory);

            Assert.IsInstanceOf<LoopDetectedProductionPlan>(plan);
            Assert.IsFalse(string.IsNullOrEmpty(plan.ErrorMessage));
        }
    }
}
