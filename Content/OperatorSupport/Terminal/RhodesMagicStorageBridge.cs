using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using MonoMod.RuntimeDetour;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.OperatorSupport;

/// <summary>Optional bridge: no compile-time Magic Storage dependency, and no placed simulator.</summary>
public sealed class RhodesMagicStorageBridge : ModSystem
{
    private static Hook modulesHook;
    private static Action requestRefresh;
    private static bool stockChanged;

    internal static void StockChanged() => stockChanged = true;

    public override void PostSetupContent()
    {
        if (Main.dedServ || !ModLoader.TryGetMod("MagicStorage", out var storage)) return;
        try
        {
            var assembly = storage.Code;
            var module = assembly.GetType("MagicStorage.EnvironmentModule", true);
            var sandbox = assembly.GetType("MagicStorage.EnvironmentSandbox", true);
            var heart = assembly.GetType("MagicStorage.Components.TEStorageHeart", true);
            var get = heart.GetMethod("GetModules", Type.EmptyTypes);
            if (get?.ReturnType != typeof(IEnumerable<>).MakeGenericType(module))
                throw new MissingMethodException(heart.FullName, "GetModules");
            var adapter = MakeModule(module, sandbox);
            typeof(RhodesMagicStorageBridge).GetMethod(nameof(Install), BindingFlags.NonPublic | BindingFlags.Static)
                .MakeGenericMethod(heart, module).Invoke(null, new[] { get, adapter });
            var ui = assembly.GetType("MagicStorage.Common.Systems.MagicUI");
            MethodInfo refresh = ui?.GetMethod("SetRefresh", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static,
                null, new[] { typeof(bool) }, null);
            if (refresh != null)
            {
                var set = refresh.CreateDelegate<Action<bool>>();
                requestRefresh = () => set(true);
            }
            else if (ui?.GetMethod("SetRefresh", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static,
                null, Type.EmptyTypes, null) is MethodInfo noArgs)
                requestRefresh = noArgs.CreateDelegate<Action>();
        }
        catch (Exception ex)
        {
            modulesHook?.Dispose();
            modulesHook = null;
            requestRefresh = null;
            Mod.Logger.Warn("Magic Storage API is not compatible with the Rhodes Island warehouse bridge.", ex);
        }
    }

    private static void Install<THeart, TModule>(MethodInfo method, TModule adapter)
    {
        modulesHook = new Hook(method,
            (Func<Func<THeart, IEnumerable<TModule>>, THeart, IEnumerable<TModule>>)((orig, self) =>
            {
                var actual = orig(self);
                return Main.netMode == NetmodeID.SinglePlayer ? actual.Append(adapter) : actual;
            }));
    }

    private static object MakeModule(Type module, Type sandbox)
    {
        var method = module.GetMethod("GetAdditionalItems", new[] { sandbox });
        var player = sandbox.GetField("player");
        if (method?.ReturnType != typeof(IEnumerable<Item>) || player?.FieldType != typeof(Player))
            throw new MissingMethodException(module.FullName, "GetAdditionalItems(EnvironmentSandbox)");

        var asm = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("RhodesWarehouseAdapter"), AssemblyBuilderAccess.RunAndCollect);
        var type = asm.DefineDynamicModule("Bridge").DefineType("RhodesWarehouseModule",
            TypeAttributes.Public | TypeAttributes.Sealed, module);
        type.DefineDefaultConstructor(MethodAttributes.Public);
        var implementation = type.DefineMethod(method.Name,
            MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.HideBySig, method.ReturnType, new[] { sandbox });
        var il = implementation.GetILGenerator();
        il.Emit(OpCodes.Ldarga_S, (byte)1);
        il.Emit(OpCodes.Ldfld, player);
        il.Emit(OpCodes.Call, typeof(RhodesMagicStorageBridge).GetMethod(nameof(GetMaterials)));
        il.Emit(OpCodes.Ret);
        type.DefineMethodOverride(implementation, method);
        return Activator.CreateInstance(type.CreateType());
    }

    // Magic Storage marks these references as module sources, so it reduces the actual
    // stock on successful recipes and never asks the storage network to withdraw it.
    public static IEnumerable<Item> GetMaterials(Player player) =>
        player == Main.LocalPlayer && RhodesMaterialWarehouse.HasTerminal(player)
            ? player.GetModPlayer<RhodesMaterialWarehouse>().Items.ToArray() : Array.Empty<Item>();

    public override void PostUpdateEverything()
    {
        if (!stockChanged) return;
        stockChanged = false;
        requestRefresh?.Invoke();
    }

    public override void Unload()
    {
        modulesHook?.Dispose();
        modulesHook = null;
        requestRefresh = null;
        stockChanged = false;
    }
}
