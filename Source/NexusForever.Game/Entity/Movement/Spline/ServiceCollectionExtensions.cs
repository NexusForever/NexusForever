using Microsoft.Extensions.DependencyInjection;
using NexusForever.Game.Abstract.Entity.Movement.Spline;
using NexusForever.Game.Abstract.Entity.Movement.Spline.Mode;
using NexusForever.Game.Abstract.Entity.Movement.Spline.Template;
using NexusForever.Game.Abstract.Entity.Movement.Spline.Type;
using NexusForever.Game.Entity.Movement.Spline.Mode;
using NexusForever.Game.Entity.Movement.Spline.Template;
using NexusForever.Game.Entity.Movement.Spline.Type;
using NexusForever.Shared;

namespace NexusForever.Game.Entity.Movement.Spline
{
    public static class ServiceCollectionExtensions
    {
        public static void AddGameEntityMovementSpline(this IServiceCollection sc)
        {
            sc.AddSingleton<ISplineManager, SplineManager>();

            sc.AddTransient<ISplineTemplatePath, SplineTemplatePath>();
            sc.AddTransient<ISplineTemplateMultiSpline, SplineTemplateMultiSpline>();
            sc.AddSingleton<IFactory<ISplineTemplateTbl>, Factory<ISplineTemplateTbl>>();
            sc.AddSingleton<IFactory<ISpline>, Factory<ISpline>>();
            sc.AddTransient<ISplineTemplateTbl, SplineTemplateTbl>();
            sc.AddTransient<ISpline, Spline>();

            sc.AddTransient<ISplineTypeFactory, SplineTypeFactory>();
            sc.AddTransient<SplineTypeCatmullRom>();
            sc.AddTransient<SplineTypeLinear>();

            sc.AddTransient<ISplineModeFactory, SplineModeFactory>();
            sc.AddTransient<SplineModeOneShot>();
            sc.AddTransient<SplineModeBackAndForth>();
            sc.AddTransient<SplineModeCyclic>();
            sc.AddTransient<SplineModeOneShotReverse>();
            sc.AddTransient<SplineModeBackAndForthReverse>();
            sc.AddTransient<SplineModeCyclicReverse>();
        }
    }
}
