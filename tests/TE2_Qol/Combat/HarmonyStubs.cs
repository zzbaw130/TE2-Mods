using System.Reflection;
using System.Reflection.Emit;

// The game's net35 Harmony runtime cannot initialize its emit helpers on net10.
// Only its reflection/instruction boundary is replaced; native instruction shapes
// and built patch metadata are separately read from the actual DLLs with Cecil.
namespace HarmonyLib
{
    [AttributeUsage(AttributeTargets.Method)] public class HarmonyPrefix:Attribute {}
    [AttributeUsage(AttributeTargets.Method)] public class HarmonyPostfix:Attribute {}
    [AttributeUsage(AttributeTargets.Method)] public class HarmonyTranspiler:Attribute {}
    public class HarmonyMethod {public Type declaringType;public string methodName;}
    [AttributeUsage(AttributeTargets.Method)] public class HarmonyPatch:Attribute
    {
        public HarmonyMethod info;
        public HarmonyPatch(Type type,string name){info=new(){declaringType=type,methodName=name};}
    }
    public static class AccessTools
    {
        const BindingFlags Flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance;
        public static MethodInfo Method(Type type,string name,Type[] parameters=null)
        {return parameters==null?type.GetMethods(Flags).Single(m=>m.Name==name):type.GetMethod(name,Flags,null,parameters,null);}
        public static MethodInfo PropertyGetter(Type type,string name)=>type.GetProperty(name,Flags).GetGetMethod(true);
        public static FieldInfo Field(Type type,string name)=>type.GetField(name,Flags);
    }
    public enum ExceptionBlockType {BeginExceptionBlock}
    public class ExceptionBlock
    {
        public ExceptionBlockType blockType;
        public ExceptionBlock(ExceptionBlockType type){blockType=type;}
    }
    public class CodeInstruction
    {
        public OpCode opcode;public object operand;
        public List<Label> labels=new();public List<ExceptionBlock> blocks=new();
        public CodeInstruction(OpCode code,object arg=null){opcode=code;operand=arg;}
        public bool Calls(MethodInfo method)=>(opcode==OpCodes.Call||opcode==OpCodes.Callvirt)&&Equals(operand,method);
        public void MoveLabelsFrom(CodeInstruction source){labels.AddRange(source.labels);source.labels.Clear();}
        public void MoveBlocksFrom(CodeInstruction source){blocks.AddRange(source.blocks);source.blocks.Clear();}
    }
}
