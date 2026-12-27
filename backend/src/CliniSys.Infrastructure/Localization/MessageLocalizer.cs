using System.Globalization;
using CliniSys.Application.Common.Interfaces;
using CliniSys.Application.Common.Localization;

namespace CliniSys.Infrastructure.Localization;

internal class MessageLocalizer : IMessageLocalizer
{
    private readonly IReadOnlyDictionary<string, string> _messages =
        LocaleMessages.Load(CultureInfo.CurrentUICulture.Name);

    public string this[string key] => _messages.GetValueOrDefault(key, key);
}
