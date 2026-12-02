// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Homeport.Modules.EInvoicing.Api.Tests.Integration.Controllers;

/// <summary>
/// The rules KoSIT fires on an instance of the test suite only because its
/// configuration bundles an older version of the EN 16931 validation
/// artefacts than the module implements. The comparison with KoSIT leaves
/// them out. The list only shrinks: the comparison fails while a listed rule
/// is either fired by the module or no longer fired by KoSIT on any instance.
/// </summary>
internal static class BundledVersionDifferences
{
    internal static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        // validation-1.3.16 counts the names and attachments of every
        // attachment (type code 916) of the header together; 1.3.17 counts
        // them per attachment (ConnectingEurope/eInvoicing-EN16931#508).
        "CII-SR-475",
        "CII-SR-476",
    };
}
