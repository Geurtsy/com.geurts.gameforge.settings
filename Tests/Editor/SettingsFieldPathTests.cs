// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Reflection;
using System.Reflection.Emit;
using Geurts.GameForge.God;
using NUnit.Framework;
using UnityEngine;

namespace Geurts.GameForge.Settings.Tests
{
    /// <summary>Exercises Settings Field Path behavior with isolated inputs and owned fixture cleanup.</summary>
    public sealed class SettingsFieldPathTests
    {
        [Serializable]
        private struct Inner
        {
            public float Speed;
            /// <summary>Stores the scalar fixture value in the innermost serialized struct.</summary>
            /// <param name="speed">The value to retain in the test structure.</param>
            public Inner(float speed) { Speed = speed; }
        }
        [Serializable]
        private struct Outer
        {
            public Inner Movement;
            /// <summary>Stores the nested movement data used by the serialized path fixture.</summary>
            /// <param name="movement">The value to retain in the test structure.</param>
            public Outer(Inner movement) { Movement = movement; }
        }
        /// <summary>Supplies nested serialized and nonserialized members for the field-path fixtures.</summary>
        [Serializable] private class Data
        {
            public Outer Nested = new Outer(new Inner(0));
            public int[] Items = null;
            public readonly int Locked = 1;
            [SerializeReference] public Data Polymorphic = null;
            public int Getter => throw new InvalidOperationException("Discovery invoked a getter");
            public string Text = null;
            public Mode Choice = default;
        }
        private enum Mode { Slow = -1, Normal = 8, Fast = 42 }
        /// <summary>Asserts nested Structs Write Back And Registration Metadata Is Inert using isolated fixture state.</summary>
        [Test] public void NestedStructsWriteBackAndRegistrationMetadataIsInert()
        {
            var path = SettingsFieldPath.Resolve(typeof(Data), "Nested.Movement.Speed"); var data = new Data();
            path.Write(data, ForgeSettingValue.Float(12.5)); Assert.That(data.Nested.Movement.Speed, Is.EqualTo(12.5f));
            Assert.That(path.Read(data).AsNumber(), Is.EqualTo(12.5)); Assert.That(path.Fields.Count, Is.EqualTo(3));
        }
        /// <summary>Asserts unsupported Paths Have Reasons Without Reading Properties using isolated fixture state.</summary>
        /// <param name="path">Explicit destination or lookup path interpreted by this owner&apos;s documented asset or filesystem contract.</param>
        [TestCase("Getter")] [TestCase("Locked")] [TestCase("Items.0")] [TestCase("Polymorphic.Text")] 
        public void UnsupportedPathsHaveReasonsWithoutReadingProperties(string path)
        { Assert.Throws<ArgumentException>(() => SettingsFieldPath.Resolve(typeof(Data), path)); }
        /// <summary>Asserts enum Uses Declared Identity And Rejects Numeric Or Unknown Values using isolated fixture state.</summary>
        [Test] public void EnumUsesDeclaredIdentityAndRejectsNumericOrUnknownValues()
        {
            var path = SettingsFieldPath.Resolve(typeof(Data), "Choice"); var data = new Data();
            path.Write(data, ForgeSettingValue.String("Fast", true)); Assert.That(data.Choice, Is.EqualTo(Mode.Fast));
            Assert.That(path.Read(data).Text, Is.EqualTo("Fast"));
            Assert.Throws<ArgumentException>(() => path.Write(data, ForgeSettingValue.String("42", true)));
            Assert.Throws<ArgumentException>(() => path.Write(data, ForgeSettingValue.Integer(42)));
        }
        /// <summary>Creates the deliberately unsupported metadata graph at runtime, retaining cycle rejection without compiling an invalid Unity serialization contract.</summary>
        [Test] public void CyclicSerializedPathIsRejectedWithoutReadingRuntimeValues()
        {
            var name = new AssemblyName("GeurtsSettingsCycle_" + Guid.NewGuid().ToString("N"));
            var assembly = AssemblyBuilder.DefineDynamicAssembly(name, AssemblyBuilderAccess.Run);
            var module = assembly.DefineDynamicModule(name.Name);
            var builder = module.DefineType("CyclicSettingsData", TypeAttributes.Public | TypeAttributes.Sealed | TypeAttributes.Serializable);
            builder.DefineField("Cycle", builder, FieldAttributes.Public);
            builder.DefineField("Text", typeof(string), FieldAttributes.Public);
            Type type = builder.CreateType();
            Assert.That(type.IsSerializable, Is.True);
            Assert.That(type.GetField("Cycle").FieldType, Is.EqualTo(type));
            Assert.That(Assert.Throws<ArgumentException>(() => SettingsFieldPath.Resolve(type, "Cycle.Text")).Message, Does.Contain("cyclic paths"));
        }
        /// <summary>Starts with an absent nested object for testing null-path handling.</summary>
        [Serializable] private class Container { public Data Data = null; }
        /// <summary>Asserts null Parents Are Not Created By Discovery Or Writing using isolated fixture state.</summary>
        [Test] public void NullParentsAreNotCreatedByDiscoveryOrWriting()
        {
            var target = new Container(); var path = SettingsFieldPath.Resolve(typeof(Container), "Data.Text");
            Assert.Throws<InvalidOperationException>(() => path.Read(target));
            Assert.Throws<InvalidOperationException>(() => path.Write(target, ForgeSettingValue.String("test"))); Assert.That(target.Data, Is.Null);
        }
    }
}
