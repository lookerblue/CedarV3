using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using System.Linq.Expressions;
using System.Reflection;

namespace CedarWeb.Client.Infrastructure;

/// <summary>
/// 从属性表达式读取 DisplayAttribute 的名称。
/// Reads the DisplayAttribute name from a property expression.
/// </summary>
public static class CdDisplayName
{
    public static string Get<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] T>(
        Expression<Func<T, object?>> selector)
    {
        ArgumentNullException.ThrowIfNull(selector);

        var body = selector.Body;
        if (body is UnaryExpression { NodeType: ExpressionType.Convert } convert)
        {
            body = convert.Operand;
        }

        if (body is not MemberExpression member)
        {
            return "";
        }

        var property = member.Member as PropertyInfo;
        if (property is null)
        {
            return member.Member.Name;
        }

        var display = property.GetCustomAttribute<DisplayAttribute>(inherit: true);
        var name = display?.GetName();
        return string.IsNullOrWhiteSpace(name) ? property.Name : name;
    }
}
