// The COM side the shim relies on. These read attributes and signatures only, so they need no ALPHACAM.
using System;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using Xunit;

namespace PathReducer.Tests
{
    public class ComContractTests
    {
        static readonly Type[] AllowedTypes = { typeof(void), typeof(object), typeof(string), typeof(int), typeof(bool) };

        [Fact]
        public void The_ProgID_is_the_shim_project_name_plus_Extension()
        {
            // The shim (VBA project PathReducer) runs CreateObject("PathReducer.Extension").
            var progId = typeof(Extension).GetCustomAttribute<ProgIdAttribute>();
            Assert.NotNull(progId);
            Assert.Equal(typeof(Extension).Assembly.GetName().Name + ".Extension", progId.Value);
        }

        [Fact]
        public void The_class_is_COM_visible_with_no_class_interface_of_its_own()
        {
            Assert.True(typeof(Extension).GetCustomAttribute<ComVisibleAttribute>()?.Value);
            Assert.Equal(ClassInterfaceType.None, typeof(Extension).GetCustomAttribute<ClassInterfaceAttribute>()?.Value);
            Assert.NotNull(typeof(Extension).GetCustomAttribute<GuidAttribute>());
            Assert.Contains(typeof(IExtension), typeof(Extension).GetInterfaces());
            Assert.NotNull(typeof(Extension).GetConstructor(Type.EmptyTypes));
        }

        [Fact]
        public void The_interface_is_IDispatch_so_the_late_bound_shim_can_call_it()
        {
            Assert.True(typeof(IExtension).GetCustomAttribute<ComVisibleAttribute>()?.Value);
            Assert.Equal(ComInterfaceType.InterfaceIsIDispatch, typeof(IExtension).GetCustomAttribute<InterfaceTypeAttribute>()?.Value);
            Assert.NotNull(typeof(IExtension).GetCustomAttribute<GuidAttribute>());
        }

        [Fact]
        public void The_interface_uses_no_ALPHACAM_types()
        {
            // RegAsm loads the DLL without ALPHACAM's assemblies next to it.
            var bad = typeof(IExtension).GetMethods()
                .SelectMany(m => m.GetParameters().Select(p => (m.Name, p.ParameterType)).Append((m.Name, m.ReturnType)))
                .Where(x => !AllowedTypes.Contains(x.Item2))
                .Select(x => $"{x.Item1}: {x.Item2}")
                .ToList();
            Assert.Empty(bad);
        }

        [Fact]
        public void NestingComplete_returns_IDispatch_so_null_arrives_as_Nothing()
        {
            var ret = typeof(IExtension).GetMethod(nameof(IExtension.NestingComplete)).ReturnParameter;
            Assert.Equal(UnmanagedType.IDispatch, ret.GetCustomAttribute<MarshalAsAttribute>()?.Value);
        }

        [Fact]
        public void The_assembly_exposes_only_the_extension_to_COM()
        {
            Assert.False(typeof(Extension).Assembly.GetCustomAttribute<ComVisibleAttribute>()?.Value ?? true);
        }

        [Fact]
        public void Events_the_extension_does_not_use_do_nothing()
        {
            var extension = new Extension();
            extension.Attach(null);
            Assert.Null(extension.NestingComplete(null, null, null));
            Assert.Equal("", extension.BeforeOutputNc(@"C:\out.nc"));
        }
    }
}
