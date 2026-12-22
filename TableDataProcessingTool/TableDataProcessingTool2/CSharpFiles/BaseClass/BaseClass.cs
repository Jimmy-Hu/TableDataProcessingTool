using ProtoBuf;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace TableDataProcessingTool2.CSharpFiles
{
    public class BaseClass
    {
        [return: NotNullIfNotNull(nameof(obj))]
        public static T? DeepClone<T>(T? obj)
        {
            if (obj == null)
            {
                return default; // Handle null input
            }
            using (var ms = new MemoryStream())
            {
                ProtoBuf.Serializer.Serialize(ms, obj);
                ms.Position = 0;
                return Serializer.Deserialize<T>(ms)!;
            }
        }

        //	Reference: https://stackoverflow.com/a/49160189/6667035
        public object? ExecuteWithReflection(string methodName, object? classInstanceInput = null, object? parameterObject = null)
        {
            Type typeInstance = this.GetType();
            MethodInfo? methodInfo = typeInstance.GetMethod(methodName);
            if (methodInfo == null)
            {
                return null;
            }

            ParameterInfo[] parameterInfo = methodInfo.GetParameters();
            object? targetInstance = classInstanceInput ?? Activator.CreateInstance(typeInstance, null);
            if (targetInstance == null)
            {
                return null;
            }

            if (parameterInfo.Length == 0)
            {
                // there is no parameter we can call with 'null'
                return methodInfo.Invoke(targetInstance, null);
            }
            else
            {
                return methodInfo.Invoke(targetInstance, new object?[] { parameterObject });
            }
        }

        //  Reference: https://stackoverflow.com/a/21416644/6667035
        public static byte[] Serialize<T>(T obj)
        {
            byte[] result;
            using (var stream = new MemoryStream())
            {
                Serializer.Serialize(stream, obj);
                result = stream.ToArray(); //GetBuffer was giving me a Protobuf.ProtoException of "Invalid field in source data: 0" when deserializing
            }
            return result;
        }

        public static T Deserialize<T>(byte[] message)
        {
            T result;
            using (var stream = new MemoryStream(message))
            {
                result = Serializer.Deserialize<T>(stream);
            }
            return result;
        }
    }
}
