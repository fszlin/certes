using System;
using AnyCli.Parameters.Parsing;

[assembly: ParameterValueParser<Uri, Certes.Cli.UriParameterParser>]

namespace Certes.Cli
{
    internal sealed class UriParameterParser : IParameterParser<Uri>
    {
        public UriParameterParser()
        {
        }

        public bool TryParse(string value, IFormatProvider provider, out Uri result)
            => Uri.TryCreate(value, UriKind.RelativeOrAbsolute, out result);
    }
}
