using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using KamiToolKit.Controls.Builders;
using VanillaPlus.Classes;
using VanillaPlus.Enums;

namespace VanillaPlus.Features.AprilFools;

public class AprilFools : GameModification {
    public override ModificationInfo ModificationInfo => new() {
        DisplayName = "April Fools",
        Description = "\nDo you dare? Let's see who the real fool is.\n\nYou've been warned.",
        Type = ModificationType.Seasonal,
        Authors = ["Evil MidoriKami"],
        CompatibilityModule = new AprilFoolsCompatabilityModule(),
        ImageName = "AprilFools.png",
        IsExperimental = true,
    };

    private AprilFoolsConfig? config;
    private List<FoolsModule>? modules;

    public override async Task OnEnableAsync() {
        config = await AprilFoolsConfig.Load();

        modules = [
            new ScrollingFools { Config = config },
            new IndecisiveFools { Config = config },
            new EmotionalDamageFools { Config = config },
            new JustMonikaFools { Config = config },
            new DutyReadyFools { Config = config },
            new FlippingOutFools { Config = config },
            new AreYouSureFools { Config = config },
        ];

        await Task.WhenAll(modules
            .Where(module => module.IsEnabledByConfig)
            .Select(module => module.EnableAsync())
        );
    }

    public override async Task OnDisableAsync() {
        await Task.WhenAll(modules?.Select(module => module.DisableAsync()) ?? []);

        modules?.Clear();
        modules = null;

        config = null;
    }

    public override void BuildConfigUi(NodeBuilder nodeBuilder) => nodeBuilder
        .Spacer(10.0f)
        .VerticalList(listBuilder => listBuilder
            .TextCentered("Suffering Toggles", 18)
            .Spacer(2.0f)
            .Separator()
            .Spacer(6.0f)
            .CheckboxRow("Invert Scroll", config?.InvertScroll ?? false, newValue => {
                Task.Run(() => modules?[0].ToggleAsync(newValue));
                config?.InvertScroll = newValue;
                config?.Save();
            }, configureCheckbox: checkbox => checkbox.TextTooltip = "What? Can't deal with a little up'n down?")
            .CheckboxRow("Indecisive", config?.Indecisive ?? false, newValue => {
                Task.Run(() => modules?[1].ToggleAsync(newValue));
                config?.Indecisive = newValue;
                config?.Save();
            }, configureCheckbox: checkbox => checkbox.TextTooltip = "Having a hard time deciding? Don't worry, I'll give you some more options!")
            .CheckboxRow("Emotional Damage", config?.EmotionalDamage ?? false, newValue => {
                Task.Run(() => modules?[2].ToggleAsync(newValue));
                config?.EmotionalDamage = newValue;
                config?.Save();
            }, configureCheckbox: checkbox => checkbox.TextTooltip = "It's self damage ya' know. Would be unfair to inflict onto others.")
            .CheckboxRow("Just Monika", config?.JustMonika ?? false, newValue => {
                Task.Run(() => modules?[3].ToggleAsync(newValue));
                config?.JustMonika = newValue;
                config?.Save();
            }, configureCheckbox: checkbox => checkbox.TextTooltip = "Just Monika.")
            .CheckboxRow("Duty Pop", config?.DutyPop ?? false, newValue => {
                Task.Run(() => modules?[4].ToggleAsync(newValue));
                config?.DutyPop = newValue;
                config?.Save();
            }, configureCheckbox: checkbox => checkbox.TextTooltip = "Queuing for lots of duties? They seem to be poppin a lot.")
            .CheckboxRow("Flipping Out", config?.FlippingOut ?? false, newValue => {
                Task.Run(() => modules?[5].ToggleAsync(newValue));
                config?.FlippingOut = newValue;
                config?.Save();
            }, configureCheckbox: checkbox => checkbox.TextTooltip = "Placeholder text, make CERTAIN to replace this before releasing or else you'll look really silly. \n    - MidoriKami")
            .CheckboxRow("Are You Sure?", config?.AreYouSure ?? false, newValue => {
                Task.Run(() => modules?[6].ToggleAsync(newValue));
                config?.AreYouSure = newValue;
                config?.Save();
            }, configureCheckbox: checkbox => checkbox.TextTooltip = "Are you sure about that? Like really sure? Like super sure?"));
}
