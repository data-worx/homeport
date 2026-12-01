// SPDX-License-Identifier: AGPL-3.0-or-later

using Homeport.Modules.EInvoicing.Domain.Documents;
using Homeport.Modules.EInvoicing.Domain.Findings;
using Homeport.Modules.EInvoicing.Domain.Rules;
using Homeport.Modules.EInvoicing.Domain.RuleSets;

namespace Homeport.Modules.EInvoicing.Domain.Tests.Unit.Rules;

public sealed class RuleCatalogTests
{
    public sealed class LoadEmbedded
    {
        // The rule IDs `BR-` and two digits of the EN 16931 validation
        // artefacts, tag validation-1.3.17, in both preprocessed schematrons.
        private static readonly string[] CoreRuleIds =
        [
            "BR-01", "BR-02", "BR-03", "BR-04", "BR-05", "BR-06", "BR-07", "BR-08", "BR-09", "BR-10",
            "BR-11", "BR-12", "BR-13", "BR-14", "BR-15", "BR-16", "BR-17", "BR-18", "BR-19", "BR-20",
            "BR-21", "BR-22", "BR-23", "BR-24", "BR-25", "BR-26", "BR-27", "BR-28", "BR-29", "BR-30",
            "BR-31", "BR-32", "BR-33", "BR-36", "BR-37", "BR-38", "BR-41", "BR-42", "BR-43", "BR-44",
            "BR-45", "BR-46", "BR-47", "BR-48", "BR-49", "BR-50", "BR-51", "BR-52", "BR-53", "BR-54",
            "BR-55", "BR-56", "BR-57", "BR-61", "BR-62", "BR-63", "BR-64", "BR-65",
        ];

        // The rule IDs `BR-CO-` of the same artefacts.
        private static readonly string[] CalculationRuleIds =
        [
            "BR-CO-03", "BR-CO-04", "BR-CO-05", "BR-CO-06", "BR-CO-07", "BR-CO-08", "BR-CO-09", "BR-CO-10",
            "BR-CO-11", "BR-CO-12", "BR-CO-13", "BR-CO-14", "BR-CO-15", "BR-CO-16", "BR-CO-17", "BR-CO-18",
            "BR-CO-19", "BR-CO-20", "BR-CO-21", "BR-CO-22", "BR-CO-23", "BR-CO-24", "BR-CO-26",
        ];

        // The rule IDs `BR-DEC-` of the same artefacts.
        private static readonly string[] DecimalRuleIds =
        [
            "BR-DEC-01", "BR-DEC-02", "BR-DEC-05", "BR-DEC-06", "BR-DEC-09", "BR-DEC-10", "BR-DEC-11",
            "BR-DEC-12", "BR-DEC-13", "BR-DEC-14", "BR-DEC-15", "BR-DEC-16", "BR-DEC-17", "BR-DEC-18",
            "BR-DEC-19", "BR-DEC-20", "BR-DEC-23", "BR-DEC-24", "BR-DEC-25", "BR-DEC-27", "BR-DEC-28",
        ];

        // The rule IDs `BR-CL-` of the same artefacts.
        private static readonly string[] CodeListRuleIds =
        [
            "BR-CL-01", "BR-CL-03", "BR-CL-04", "BR-CL-05", "BR-CL-06", "BR-CL-07", "BR-CL-08", "BR-CL-10",
            "BR-CL-11", "BR-CL-13", "BR-CL-14", "BR-CL-15", "BR-CL-16", "BR-CL-17", "BR-CL-18", "BR-CL-19",
            "BR-CL-20", "BR-CL-21", "BR-CL-22", "BR-CL-23", "BR-CL-24", "BR-CL-25", "BR-CL-26",
        ];

        // The rule IDs of the VAT categories, `BR-S-` to `BR-B-`, of the same artefacts.
        private static readonly string[] VatCategoryRuleIds =
        [
            "BR-S-01", "BR-S-02", "BR-S-03", "BR-S-04", "BR-S-05", "BR-S-06", "BR-S-07", "BR-S-08", "BR-S-09", "BR-S-10",
            "BR-Z-01", "BR-Z-02", "BR-Z-03", "BR-Z-04", "BR-Z-05", "BR-Z-06", "BR-Z-07", "BR-Z-08", "BR-Z-09", "BR-Z-10",
            "BR-E-01", "BR-E-02", "BR-E-03", "BR-E-04", "BR-E-05", "BR-E-06", "BR-E-07", "BR-E-08", "BR-E-09", "BR-E-10",
            "BR-AE-01", "BR-AE-02", "BR-AE-03", "BR-AE-04", "BR-AE-05", "BR-AE-06", "BR-AE-07", "BR-AE-08", "BR-AE-09", "BR-AE-10",
            "BR-IC-01", "BR-IC-02", "BR-IC-03", "BR-IC-04", "BR-IC-05", "BR-IC-06", "BR-IC-07", "BR-IC-08", "BR-IC-09", "BR-IC-10",
            "BR-IC-11", "BR-IC-12", "BR-IG-01", "BR-IG-02", "BR-IG-03", "BR-IG-04", "BR-IG-05", "BR-IG-06", "BR-IG-07", "BR-IG-08",
            "BR-IG-09", "BR-IG-10", "BR-IP-01", "BR-IP-02", "BR-IP-03", "BR-IP-04", "BR-IP-05", "BR-IP-06", "BR-IP-07", "BR-IP-08",
            "BR-IP-09", "BR-IP-10", "BR-G-01", "BR-G-02", "BR-G-03", "BR-G-04", "BR-G-05", "BR-G-06", "BR-G-07", "BR-G-08",
            "BR-G-09", "BR-G-10", "BR-O-01", "BR-O-02", "BR-O-03", "BR-O-04", "BR-O-05", "BR-O-06", "BR-O-07", "BR-O-08",
            "BR-O-09", "BR-O-10", "BR-O-11", "BR-O-12", "BR-O-13", "BR-O-14", "BR-B-01", "BR-B-02",
        ];

        // The rule IDs `UBL-CR-`, `UBL-SR-` and `UBL-DT-` of the same artefacts, in their
        // preprocessed schematron of UBL.
        private static readonly string[] UblSyntaxRuleIds =
        [
            "UBL-CR-001", "UBL-CR-002", "UBL-CR-003", "UBL-CR-004", "UBL-CR-005", "UBL-CR-006", "UBL-CR-007", "UBL-CR-008", "UBL-CR-009", "UBL-CR-010",
            "UBL-CR-011", "UBL-CR-012", "UBL-CR-013", "UBL-CR-014", "UBL-CR-015", "UBL-CR-016", "UBL-CR-017", "UBL-CR-018", "UBL-CR-019", "UBL-CR-020",
            "UBL-CR-021", "UBL-CR-022", "UBL-CR-023", "UBL-CR-024", "UBL-CR-025", "UBL-CR-026", "UBL-CR-027", "UBL-CR-028", "UBL-CR-029", "UBL-CR-030",
            "UBL-CR-031", "UBL-CR-032", "UBL-CR-033", "UBL-CR-034", "UBL-CR-035", "UBL-CR-036", "UBL-CR-037", "UBL-CR-038", "UBL-CR-039", "UBL-CR-040",
            "UBL-CR-041", "UBL-CR-042", "UBL-CR-043", "UBL-CR-044", "UBL-CR-045", "UBL-CR-046", "UBL-CR-047", "UBL-CR-048", "UBL-CR-049", "UBL-CR-050",
            "UBL-CR-051", "UBL-CR-052", "UBL-CR-053", "UBL-CR-054", "UBL-CR-055", "UBL-CR-056", "UBL-CR-057", "UBL-CR-058", "UBL-CR-059", "UBL-CR-060",
            "UBL-CR-061", "UBL-CR-062", "UBL-CR-063", "UBL-CR-064", "UBL-CR-065", "UBL-CR-066", "UBL-CR-067", "UBL-CR-068", "UBL-CR-069", "UBL-CR-070",
            "UBL-CR-071", "UBL-CR-072", "UBL-CR-073", "UBL-CR-074", "UBL-CR-075", "UBL-CR-076", "UBL-CR-077", "UBL-CR-078", "UBL-CR-079", "UBL-CR-080",
            "UBL-CR-081", "UBL-CR-082", "UBL-CR-083", "UBL-CR-084", "UBL-CR-085", "UBL-CR-086", "UBL-CR-087", "UBL-CR-088", "UBL-CR-089", "UBL-CR-090",
            "UBL-CR-091", "UBL-CR-092", "UBL-CR-093", "UBL-CR-094", "UBL-CR-095", "UBL-CR-096", "UBL-CR-097", "UBL-CR-098", "UBL-CR-099", "UBL-CR-100",
            "UBL-CR-101", "UBL-CR-102", "UBL-CR-103", "UBL-CR-104", "UBL-CR-105", "UBL-CR-106", "UBL-CR-107", "UBL-CR-108", "UBL-CR-109", "UBL-CR-110",
            "UBL-CR-111", "UBL-CR-112", "UBL-CR-113", "UBL-CR-114", "UBL-CR-115", "UBL-CR-116", "UBL-CR-117", "UBL-CR-118", "UBL-CR-119", "UBL-CR-121",
            "UBL-CR-122", "UBL-CR-123", "UBL-CR-124", "UBL-CR-125", "UBL-CR-126", "UBL-CR-127", "UBL-CR-128", "UBL-CR-129", "UBL-CR-130", "UBL-CR-131",
            "UBL-CR-132", "UBL-CR-133", "UBL-CR-134", "UBL-CR-135", "UBL-CR-136", "UBL-CR-137", "UBL-CR-138", "UBL-CR-139", "UBL-CR-140", "UBL-CR-141",
            "UBL-CR-142", "UBL-CR-143", "UBL-CR-144", "UBL-CR-145", "UBL-CR-146", "UBL-CR-147", "UBL-CR-148", "UBL-CR-149", "UBL-CR-150", "UBL-CR-151",
            "UBL-CR-152", "UBL-CR-153", "UBL-CR-154", "UBL-CR-155", "UBL-CR-156", "UBL-CR-157", "UBL-CR-158", "UBL-CR-159", "UBL-CR-160", "UBL-CR-161",
            "UBL-CR-162", "UBL-CR-163", "UBL-CR-164", "UBL-CR-165", "UBL-CR-166", "UBL-CR-167", "UBL-CR-168", "UBL-CR-169", "UBL-CR-170", "UBL-CR-171",
            "UBL-CR-172", "UBL-CR-173", "UBL-CR-174", "UBL-CR-175", "UBL-CR-176", "UBL-CR-177", "UBL-CR-178", "UBL-CR-179", "UBL-CR-180", "UBL-CR-181",
            "UBL-CR-182", "UBL-CR-183", "UBL-CR-184", "UBL-CR-185", "UBL-CR-186", "UBL-CR-187", "UBL-CR-188", "UBL-CR-189", "UBL-CR-190", "UBL-CR-191",
            "UBL-CR-192", "UBL-CR-193", "UBL-CR-194", "UBL-CR-195", "UBL-CR-196", "UBL-CR-197", "UBL-CR-198", "UBL-CR-199", "UBL-CR-200", "UBL-CR-201",
            "UBL-CR-202", "UBL-CR-203", "UBL-CR-204", "UBL-CR-205", "UBL-CR-206", "UBL-CR-207", "UBL-CR-208", "UBL-CR-209", "UBL-CR-210", "UBL-CR-211",
            "UBL-CR-212", "UBL-CR-213", "UBL-CR-214", "UBL-CR-215", "UBL-CR-216", "UBL-CR-217", "UBL-CR-218", "UBL-CR-219", "UBL-CR-220", "UBL-CR-221",
            "UBL-CR-222", "UBL-CR-223", "UBL-CR-224", "UBL-CR-225", "UBL-CR-226", "UBL-CR-227", "UBL-CR-228", "UBL-CR-229", "UBL-CR-230", "UBL-CR-231",
            "UBL-CR-232", "UBL-CR-233", "UBL-CR-234", "UBL-CR-235", "UBL-CR-236", "UBL-CR-237", "UBL-CR-238", "UBL-CR-239", "UBL-CR-240", "UBL-CR-241",
            "UBL-CR-242", "UBL-CR-243", "UBL-CR-244", "UBL-CR-245", "UBL-CR-246", "UBL-CR-247", "UBL-CR-248", "UBL-CR-249", "UBL-CR-250", "UBL-CR-251",
            "UBL-CR-252", "UBL-CR-253", "UBL-CR-254", "UBL-CR-255", "UBL-CR-256", "UBL-CR-257", "UBL-CR-258", "UBL-CR-259", "UBL-CR-260", "UBL-CR-261",
            "UBL-CR-262", "UBL-CR-263", "UBL-CR-264", "UBL-CR-265", "UBL-CR-266", "UBL-CR-267", "UBL-CR-268", "UBL-CR-269", "UBL-CR-270", "UBL-CR-271",
            "UBL-CR-272", "UBL-CR-273", "UBL-CR-274", "UBL-CR-275", "UBL-CR-276", "UBL-CR-277", "UBL-CR-278", "UBL-CR-279", "UBL-CR-280", "UBL-CR-281",
            "UBL-CR-282", "UBL-CR-283", "UBL-CR-284", "UBL-CR-285", "UBL-CR-286", "UBL-CR-287", "UBL-CR-288", "UBL-CR-289", "UBL-CR-290", "UBL-CR-291",
            "UBL-CR-292", "UBL-CR-293", "UBL-CR-294", "UBL-CR-295", "UBL-CR-296", "UBL-CR-297", "UBL-CR-298", "UBL-CR-299", "UBL-CR-300", "UBL-CR-301",
            "UBL-CR-302", "UBL-CR-303", "UBL-CR-304", "UBL-CR-305", "UBL-CR-306", "UBL-CR-307", "UBL-CR-308", "UBL-CR-309", "UBL-CR-310", "UBL-CR-311",
            "UBL-CR-312", "UBL-CR-313", "UBL-CR-314", "UBL-CR-315", "UBL-CR-316", "UBL-CR-317", "UBL-CR-318", "UBL-CR-319", "UBL-CR-320", "UBL-CR-321",
            "UBL-CR-322", "UBL-CR-323", "UBL-CR-324", "UBL-CR-325", "UBL-CR-326", "UBL-CR-327", "UBL-CR-328", "UBL-CR-329", "UBL-CR-330", "UBL-CR-331",
            "UBL-CR-332", "UBL-CR-333", "UBL-CR-334", "UBL-CR-335", "UBL-CR-336", "UBL-CR-337", "UBL-CR-338", "UBL-CR-339", "UBL-CR-340", "UBL-CR-341",
            "UBL-CR-342", "UBL-CR-343", "UBL-CR-344", "UBL-CR-345", "UBL-CR-346", "UBL-CR-347", "UBL-CR-348", "UBL-CR-349", "UBL-CR-350", "UBL-CR-351",
            "UBL-CR-352", "UBL-CR-353", "UBL-CR-354", "UBL-CR-355", "UBL-CR-356", "UBL-CR-357", "UBL-CR-358", "UBL-CR-359", "UBL-CR-360", "UBL-CR-361",
            "UBL-CR-362", "UBL-CR-363", "UBL-CR-364", "UBL-CR-365", "UBL-CR-366", "UBL-CR-367", "UBL-CR-368", "UBL-CR-369", "UBL-CR-370", "UBL-CR-371",
            "UBL-CR-372", "UBL-CR-373", "UBL-CR-374", "UBL-CR-375", "UBL-CR-376", "UBL-CR-377", "UBL-CR-378", "UBL-CR-379", "UBL-CR-380", "UBL-CR-381",
            "UBL-CR-382", "UBL-CR-383", "UBL-CR-384", "UBL-CR-385", "UBL-CR-386", "UBL-CR-387", "UBL-CR-388", "UBL-CR-389", "UBL-CR-390", "UBL-CR-391",
            "UBL-CR-392", "UBL-CR-393", "UBL-CR-394", "UBL-CR-395", "UBL-CR-396", "UBL-CR-397", "UBL-CR-398", "UBL-CR-399", "UBL-CR-400", "UBL-CR-401",
            "UBL-CR-402", "UBL-CR-403", "UBL-CR-404", "UBL-CR-405", "UBL-CR-406", "UBL-CR-407", "UBL-CR-408", "UBL-CR-409", "UBL-CR-410", "UBL-CR-411",
            "UBL-CR-412", "UBL-CR-413", "UBL-CR-414", "UBL-CR-415", "UBL-CR-416", "UBL-CR-417", "UBL-CR-418", "UBL-CR-419", "UBL-CR-420", "UBL-CR-421",
            "UBL-CR-422", "UBL-CR-424", "UBL-CR-425", "UBL-CR-426", "UBL-CR-427", "UBL-CR-428", "UBL-CR-429", "UBL-CR-430", "UBL-CR-431", "UBL-CR-432",
            "UBL-CR-433", "UBL-CR-434", "UBL-CR-435", "UBL-CR-436", "UBL-CR-437", "UBL-CR-438", "UBL-CR-439", "UBL-CR-440", "UBL-CR-441", "UBL-CR-442",
            "UBL-CR-443", "UBL-CR-444", "UBL-CR-445", "UBL-CR-446", "UBL-CR-447", "UBL-CR-448", "UBL-CR-449", "UBL-CR-450", "UBL-CR-451", "UBL-CR-452",
            "UBL-CR-453", "UBL-CR-454", "UBL-CR-455", "UBL-CR-456", "UBL-CR-457", "UBL-CR-458", "UBL-CR-459", "UBL-CR-460", "UBL-CR-461", "UBL-CR-462",
            "UBL-CR-463", "UBL-CR-464", "UBL-CR-465", "UBL-CR-466", "UBL-CR-467", "UBL-CR-468", "UBL-CR-469", "UBL-CR-470", "UBL-CR-471", "UBL-CR-472",
            "UBL-CR-473", "UBL-CR-474", "UBL-CR-475", "UBL-CR-476", "UBL-CR-477", "UBL-CR-478", "UBL-CR-479", "UBL-CR-480", "UBL-CR-481", "UBL-CR-482",
            "UBL-CR-483", "UBL-CR-484", "UBL-CR-485", "UBL-CR-486", "UBL-CR-487", "UBL-CR-488", "UBL-CR-489", "UBL-CR-490", "UBL-CR-491", "UBL-CR-492",
            "UBL-CR-493", "UBL-CR-494", "UBL-CR-495", "UBL-CR-496", "UBL-CR-497", "UBL-CR-498", "UBL-CR-499", "UBL-CR-500", "UBL-CR-501", "UBL-CR-502",
            "UBL-CR-503", "UBL-CR-504", "UBL-CR-505", "UBL-CR-506", "UBL-CR-507", "UBL-CR-508", "UBL-CR-509", "UBL-CR-510", "UBL-CR-511", "UBL-CR-512",
            "UBL-CR-513", "UBL-CR-514", "UBL-CR-515", "UBL-CR-516", "UBL-CR-517", "UBL-CR-518", "UBL-CR-519", "UBL-CR-520", "UBL-CR-521", "UBL-CR-522",
            "UBL-CR-523", "UBL-CR-524", "UBL-CR-525", "UBL-CR-526", "UBL-CR-527", "UBL-CR-528", "UBL-CR-529", "UBL-CR-530", "UBL-CR-531", "UBL-CR-532",
            "UBL-CR-533", "UBL-CR-534", "UBL-CR-535", "UBL-CR-537", "UBL-CR-538", "UBL-CR-539", "UBL-CR-540", "UBL-CR-541", "UBL-CR-542", "UBL-CR-543",
            "UBL-CR-544", "UBL-CR-545", "UBL-CR-546", "UBL-CR-547", "UBL-CR-548", "UBL-CR-549", "UBL-CR-550", "UBL-CR-551", "UBL-CR-552", "UBL-CR-553",
            "UBL-CR-554", "UBL-CR-555", "UBL-CR-556", "UBL-CR-557", "UBL-CR-558", "UBL-CR-559", "UBL-CR-560", "UBL-CR-561", "UBL-CR-562", "UBL-CR-563",
            "UBL-CR-564", "UBL-CR-565", "UBL-CR-566", "UBL-CR-567", "UBL-CR-568", "UBL-CR-569", "UBL-CR-570", "UBL-CR-571", "UBL-CR-572", "UBL-CR-573",
            "UBL-CR-574", "UBL-CR-575", "UBL-CR-576", "UBL-CR-577", "UBL-CR-578", "UBL-CR-579", "UBL-CR-580", "UBL-CR-581", "UBL-CR-582", "UBL-CR-583",
            "UBL-CR-584", "UBL-CR-585", "UBL-CR-586", "UBL-CR-587", "UBL-CR-588", "UBL-CR-589", "UBL-CR-590", "UBL-CR-591", "UBL-CR-592", "UBL-CR-593",
            "UBL-CR-594", "UBL-CR-595", "UBL-CR-596", "UBL-CR-597", "UBL-CR-598", "UBL-CR-599", "UBL-CR-600", "UBL-CR-601", "UBL-CR-602", "UBL-CR-603",
            "UBL-CR-604", "UBL-CR-605", "UBL-CR-606", "UBL-CR-607", "UBL-CR-608", "UBL-CR-609", "UBL-CR-610", "UBL-CR-611", "UBL-CR-612", "UBL-CR-613",
            "UBL-CR-614", "UBL-CR-615", "UBL-CR-616", "UBL-CR-617", "UBL-CR-618", "UBL-CR-619", "UBL-CR-620", "UBL-CR-621", "UBL-CR-622", "UBL-CR-623",
            "UBL-CR-624", "UBL-CR-625", "UBL-CR-626", "UBL-CR-627", "UBL-CR-628", "UBL-CR-629", "UBL-CR-630", "UBL-CR-632", "UBL-CR-633", "UBL-CR-634",
            "UBL-CR-635", "UBL-CR-636", "UBL-CR-637", "UBL-CR-638", "UBL-CR-639", "UBL-CR-640", "UBL-CR-641", "UBL-CR-642", "UBL-CR-643", "UBL-CR-644",
            "UBL-CR-645", "UBL-CR-646", "UBL-CR-647", "UBL-CR-648", "UBL-CR-649", "UBL-CR-650", "UBL-CR-651", "UBL-CR-652", "UBL-CR-653", "UBL-CR-654",
            "UBL-CR-655", "UBL-CR-656", "UBL-CR-657", "UBL-CR-658", "UBL-CR-659", "UBL-CR-660", "UBL-CR-661", "UBL-CR-662", "UBL-CR-663", "UBL-CR-664",
            "UBL-CR-665", "UBL-CR-666", "UBL-CR-667", "UBL-CR-668", "UBL-CR-669", "UBL-CR-670", "UBL-CR-671", "UBL-CR-672", "UBL-CR-673", "UBL-CR-674",
            "UBL-CR-675", "UBL-CR-676", "UBL-CR-677", "UBL-CR-678", "UBL-CR-679", "UBL-CR-680", "UBL-CR-681", "UBL-CR-682", "UBL-DT-01", "UBL-DT-06",
            "UBL-DT-07", "UBL-DT-08", "UBL-DT-09", "UBL-DT-10", "UBL-DT-11", "UBL-DT-12", "UBL-DT-13", "UBL-DT-14", "UBL-DT-15", "UBL-DT-16",
            "UBL-DT-17", "UBL-DT-18", "UBL-DT-19", "UBL-DT-20", "UBL-DT-21", "UBL-DT-22", "UBL-DT-23", "UBL-DT-24", "UBL-DT-25", "UBL-DT-26",
            "UBL-DT-27", "UBL-DT-28", "UBL-SR-01", "UBL-SR-02", "UBL-SR-03", "UBL-SR-04", "UBL-SR-05", "UBL-SR-06", "UBL-SR-07", "UBL-SR-08",
            "UBL-SR-09", "UBL-SR-10", "UBL-SR-11", "UBL-SR-12", "UBL-SR-13", "UBL-SR-14", "UBL-SR-15", "UBL-SR-16", "UBL-SR-17", "UBL-SR-18",
            "UBL-SR-19", "UBL-SR-20", "UBL-SR-21", "UBL-SR-22", "UBL-SR-23", "UBL-SR-24", "UBL-SR-25", "UBL-SR-26", "UBL-SR-27", "UBL-SR-28",
            "UBL-SR-29", "UBL-SR-30", "UBL-SR-31", "UBL-SR-32", "UBL-SR-33", "UBL-SR-34", "UBL-SR-35", "UBL-SR-36", "UBL-SR-37", "UBL-SR-39",
            "UBL-SR-40", "UBL-SR-42", "UBL-SR-43", "UBL-SR-44", "UBL-SR-45", "UBL-SR-46", "UBL-SR-47", "UBL-SR-48", "UBL-SR-49", "UBL-SR-50",
            "UBL-SR-51", "UBL-SR-52", "UBL-SR-53", "UBL-SR-54", "UBL-SR-55", "UBL-SR-56", "UBL-SR-57", "UBL-SR-58",
        ];

        // The rule IDs `BR-DE-`, `BR-DE-TMP-` and `BR-TMP-` but BR-TMP-CVD-01 of the
        // XRechnung schematron, tag v2.6.0, in its schematron of UBL or of CII.
        private static readonly string[] XRechnungRuleIds =
        [
            "BR-DE-1", "BR-DE-2", "BR-DE-3", "BR-DE-4", "BR-DE-5", "BR-DE-6", "BR-DE-7", "BR-DE-8", "BR-DE-9", "BR-DE-10",
            "BR-DE-11", "BR-DE-14", "BR-DE-15", "BR-DE-16", "BR-DE-17", "BR-DE-18", "BR-DE-19", "BR-DE-20", "BR-DE-21", "BR-DE-22",
            "BR-DE-23-a", "BR-DE-23-b", "BR-DE-24-a", "BR-DE-24-b", "BR-DE-25-a", "BR-DE-25-b", "BR-DE-26", "BR-DE-27", "BR-DE-28", "BR-DE-30",
            "BR-DE-31", "BR-DE-TMP-32", "BR-TMP-2", "BR-TMP-3", "BR-TMP-4", "BR-TMP-5", "BR-TMP-6", "BR-TMP-7",
        ];

        // The rule IDs `BR-DEX-` of the same schematron.
        private static readonly string[] XRechnungExtensionRuleIds =
        [
            "BR-DEX-01", "BR-DEX-02", "BR-DEX-03", "BR-DEX-04", "BR-DEX-05", "BR-DEX-06", "BR-DEX-07", "BR-DEX-08",
            "BR-DEX-09", "BR-DEX-10", "BR-DEX-11", "BR-DEX-12", "BR-DEX-13", "BR-DEX-14", "BR-DEX-15",
        ];

        // The rule IDs `BR-DE-CVD-` and BR-TMP-CVD-01 of the same schematron.
        private static readonly string[] XRechnungCvdRuleIds =
        [
            "BR-DE-CVD-01", "BR-DE-CVD-02", "BR-DE-CVD-03", "BR-DE-CVD-04", "BR-DE-CVD-05", "BR-DE-CVD-06-a", "BR-DE-CVD-06-b", "BR-TMP-CVD-01",
        ];

        private static readonly RuleCatalog Catalog = RuleCatalog.LoadEmbedded();

        private static IEnumerable<RuleDefinition> En16931Rules => Catalog.Rules.Where(rule => rule.Standard == "EN 16931 validation artefacts");

        [Fact]
        public void Lists_The_Core_Rules_Of_The_Validation_Artefacts() =>
            Assert.Equal(CoreRuleIds, Catalog.Rules.Where(rule => rule.Group == "EN 16931 core rules").Select(rule => rule.Id));

        [Fact]
        public void Lists_The_Calculation_Rules_Of_The_Validation_Artefacts() =>
            Assert.Equal(CalculationRuleIds, Catalog.Rules.Where(rule => rule.Group == "EN 16931 calculation rules").Select(rule => rule.Id));

        [Fact]
        public void Lists_The_Decimal_Rules_Of_The_Validation_Artefacts() =>
            Assert.Equal(DecimalRuleIds, Catalog.Rules.Where(rule => rule.Group == "EN 16931 decimal rules").Select(rule => rule.Id));

        [Fact]
        public void Lists_The_Code_List_Rules_Of_The_Validation_Artefacts() =>
            Assert.Equal(CodeListRuleIds, Catalog.Rules.Where(rule => rule.Group == "EN 16931 code-list rules").Select(rule => rule.Id));

        [Fact]
        public void Lists_The_Vat_Category_Rules_Of_The_Validation_Artefacts() =>
            Assert.Equal(VatCategoryRuleIds, Catalog.Rules.Where(rule => rule.Group == "EN 16931 VAT category rules").Select(rule => rule.Id));

        [Fact]
        public void Lists_The_Ubl_Syntax_Rules_Of_The_Validation_Artefacts() =>
            Assert.Equal(UblSyntaxRuleIds, Catalog.Rules.Where(rule => rule.Group == "EN 16931 UBL syntax rules").Select(rule => rule.Id));

        [Fact]
        public void Lists_The_Rules_Of_The_XRechnung_Schematron() =>
            Assert.Equal(XRechnungRuleIds, Catalog.Rules.Where(rule => rule.Group == "XRechnung rules").Select(rule => rule.Id));

        [Fact]
        public void Lists_The_Extension_Rules_Of_The_XRechnung_Schematron() =>
            Assert.Equal(XRechnungExtensionRuleIds, Catalog.Rules.Where(rule => rule.Group == "XRechnung Extension rules").Select(rule => rule.Id));

        [Fact]
        public void Lists_The_Cvd_Rules_Of_The_XRechnung_Schematron() =>
            Assert.Equal(XRechnungCvdRuleIds, Catalog.Rules.Where(rule => rule.Group == "XRechnung CVD rules").Select(rule => rule.Id));

        [Fact]
        public void Checks_The_XRechnung_Rules_Under_Every_Rule_Set_Of_XRechnung() =>
            Assert.All(
                Catalog.Rules.Where(rule => rule.Group == "XRechnung rules"),
                rule => Assert.Equal(new HashSet<RuleSet> { RuleSet.XRechnung, RuleSet.XRechnungExtension, RuleSet.XRechnungCvd }, rule.RuleSets));

        [Fact]
        public void Checks_The_Extension_Rules_Only_Under_XRechnung_Extension() =>
            Assert.All(
                Catalog.Rules.Where(rule => rule.Group == "XRechnung Extension rules"),
                rule => Assert.Equal(new HashSet<RuleSet> { RuleSet.XRechnungExtension }, rule.RuleSets));

        [Fact]
        public void Checks_The_Cvd_Rules_Only_Under_XRechnung_CVD() =>
            Assert.All(
                Catalog.Rules.Where(rule => rule.Group == "XRechnung CVD rules"),
                rule => Assert.Equal(new HashSet<RuleSet> { RuleSet.XRechnungCvd }, rule.RuleSets));

        [Fact]
        public void Takes_The_XRechnung_Rules_From_The_XRechnung_Schematron() =>
            Assert.All(
                Catalog.Rules.Where(rule => rule.Group.StartsWith("XRechnung ", StringComparison.Ordinal)),
                rule => Assert.Equal("XRechnung Schematron", rule.Standard));

        [Fact]
        public void Words_The_Cii_Message_Only_Of_The_Rules_Of_Igic_And_Ipsi() =>
            Assert.Equal(
                VatCategoryRuleIds.Where(id => id.StartsWith("BR-IG-", StringComparison.Ordinal) || id.StartsWith("BR-IP-", StringComparison.Ordinal)),
                Catalog.Rules.Where(rule => rule.MessageInCii is not null).Select(rule => rule.Id));

        [Fact]
        public void Lists_Only_Rules_The_Module_Implements() =>
            Assert.Empty(Catalog.Rules.Select(rule => rule.Id).Except(InvoiceRules.Implementations.Keys));

        [Fact]
        public void Implements_Only_Rules_It_Lists() =>
            Assert.Empty(InvoiceRules.Implementations.Keys.Except(Catalog.Rules.Select(rule => rule.Id)));

        [Fact]
        public void Checks_The_Rules_Of_EN_16931_Under_Every_Rule_Set() =>
            Assert.All(En16931Rules, rule => Assert.Equal(Enum.GetValues<RuleSet>().ToHashSet(), rule.RuleSets));

        [Fact]
        public void Takes_Every_Rule_From_A_Standard_The_Module_Declares() =>
            Assert.All(Catalog.Rules, rule => Assert.Contains(rule.Standard, new[] { "EN 16931 validation artefacts", "XRechnung Schematron" }));

        [Fact]
        public void Weighs_BR_51_As_A_Warning_In_Ubl_And_Fatal_In_Cii()
        {
            var rule = Catalog.Rules.Single(rule => rule.Id == "BR-51");

            Assert.Equal(
                (FindingSeverity.Warning, FindingSeverity.Warning, FindingSeverity.Fatal),
                (rule.SeverityIn(InvoiceSyntax.UblInvoice, RuleSet.En16931), rule.SeverityIn(InvoiceSyntax.UblCreditNote, RuleSet.En16931), rule.SeverityIn(InvoiceSyntax.Cii, RuleSet.En16931)));
        }

        [Fact]
        public void Weighs_BR_CO_16_As_Information_Only_In_A_Ubl_Invoice_Of_XRechnung_Extension()
        {
            var rule = Catalog.Rules.Single(rule => rule.Id == "BR-CO-16");

            Assert.Equal(
                (FindingSeverity.Information, FindingSeverity.Fatal, FindingSeverity.Fatal, FindingSeverity.Fatal),
                (rule.SeverityIn(InvoiceSyntax.UblInvoice, RuleSet.XRechnungExtension),
                    rule.SeverityIn(InvoiceSyntax.UblCreditNote, RuleSet.XRechnungExtension),
                    rule.SeverityIn(InvoiceSyntax.Cii, RuleSet.XRechnungExtension),
                    rule.SeverityIn(InvoiceSyntax.UblInvoice, RuleSet.XRechnung)));
        }

        [Theory]
        [InlineData("BR-CL-21", FindingSeverity.Warning)]
        [InlineData("BR-CL-23", FindingSeverity.Warning)]
        public void Weighs_A_Code_List_Rule_As_The_XRechnung_Configuration_Does(string id, FindingSeverity severity) =>
            Assert.All(
                Enum.GetValues<InvoiceSyntax>(),
                syntax => Assert.Equal(severity, Catalog.Rules.Single(rule => rule.Id == id).SeverityIn(syntax, RuleSet.XRechnung)));

        [Theory]
        [InlineData("BR-CL-10", FindingSeverity.Information)]
        [InlineData("BR-CL-11", FindingSeverity.Information)]
        [InlineData("BR-CL-21", FindingSeverity.Information)]
        [InlineData("BR-CL-23", FindingSeverity.Warning)]
        [InlineData("BR-CL-24", FindingSeverity.Information)]
        [InlineData("BR-CL-25", FindingSeverity.Information)]
        [InlineData("BR-CL-26", FindingSeverity.Information)]
        public void Weighs_A_Code_List_Rule_As_The_XRechnung_Extension_Configuration_Does(string id, FindingSeverity severity)
        {
            var rule = Catalog.Rules.Single(rule => rule.Id == id);

            Assert.Equal((severity, severity), (rule.SeverityIn(InvoiceSyntax.UblInvoice, RuleSet.XRechnungExtension), rule.SeverityIn(InvoiceSyntax.Cii, RuleSet.XRechnungExtension)));
        }

        [Theory]
        [InlineData("BR-CL-13", FindingSeverity.Information)]
        [InlineData("BR-CL-21", FindingSeverity.Warning)]
        [InlineData("BR-CL-23", FindingSeverity.Warning)]
        public void Weighs_A_Code_List_Rule_As_The_XRechnung_CVD_Configuration_Does(string id, FindingSeverity severity) =>
            Assert.All(
                Enum.GetValues<InvoiceSyntax>(),
                syntax => Assert.Equal(severity, Catalog.Rules.Single(rule => rule.Id == id).SeverityIn(syntax, RuleSet.XRechnungCvd)));

        [Fact]
        public void Weighs_BR_CL_13_As_Fatal_Under_XRechnung() =>
            Assert.All(
                Enum.GetValues<InvoiceSyntax>(),
                syntax => Assert.Equal(FindingSeverity.Fatal, Catalog.Rules.Single(rule => rule.Id == "BR-CL-13").SeverityIn(syntax, RuleSet.XRechnung)));

        [Fact]
        public void Weighs_The_Code_List_Rules_As_Fatal_Under_EN_16931() =>
            Assert.All(
                Catalog.Rules.Where(rule => rule.Group == "EN 16931 code-list rules"),
                rule => Assert.Equal(FindingSeverity.Fatal, rule.SeverityIn(InvoiceSyntax.UblInvoice, RuleSet.En16931)));

        [Fact]
        public void Weighs_UBL_CR_646_As_The_XRechnung_Configurations_Do()
        {
            var rule = Catalog.Rules.Single(rule => rule.Id == "UBL-CR-646");

            Assert.Equal(
                (FindingSeverity.Warning, FindingSeverity.Fatal, FindingSeverity.Warning, FindingSeverity.Fatal, FindingSeverity.Fatal, FindingSeverity.Information),
                (rule.SeverityIn(InvoiceSyntax.UblInvoice, RuleSet.En16931),
                    rule.SeverityIn(InvoiceSyntax.UblInvoice, RuleSet.XRechnung),
                    rule.SeverityIn(InvoiceSyntax.UblCreditNote, RuleSet.XRechnung),
                    rule.SeverityIn(InvoiceSyntax.UblInvoice, RuleSet.XRechnungCvd),
                    rule.SeverityIn(InvoiceSyntax.UblCreditNote, RuleSet.XRechnungCvd),
                    rule.SeverityIn(InvoiceSyntax.UblInvoice, RuleSet.XRechnungExtension)));
        }

        [Fact]
        public void Weighs_UBL_CR_470_As_Information_Only_In_A_Ubl_Invoice_Of_XRechnung_Extension()
        {
            var rule = Catalog.Rules.Single(rule => rule.Id == "UBL-CR-470");

            Assert.Equal(
                (FindingSeverity.Information, FindingSeverity.Warning, FindingSeverity.Warning),
                (rule.SeverityIn(InvoiceSyntax.UblInvoice, RuleSet.XRechnungExtension),
                    rule.SeverityIn(InvoiceSyntax.UblCreditNote, RuleSet.XRechnungExtension),
                    rule.SeverityIn(InvoiceSyntax.UblInvoice, RuleSet.XRechnung)));
        }

        [Fact]
        public void Gives_A_Reason_For_Every_Override() =>
            Assert.All(Catalog.Rules.SelectMany(rule => rule.Overrides), entry => Assert.False(string.IsNullOrWhiteSpace(entry.Reason)));

        [Fact]
        public void Names_A_Business_Term_For_Every_Semantic_Rule_Of_EN_16931() =>
            Assert.All(En16931Rules.Where(rule => rule.Group != "EN 16931 UBL syntax rules"), rule => Assert.Matches("^B[TG]-[0-9]+$", rule.BusinessTerm));

        [Fact]
        public void Names_Only_Business_Terms_Of_EN_16931() =>
            Assert.All(Catalog.Rules.Where(rule => rule.BusinessTerm is not null), rule => Assert.Matches("^B[TG]-[0-9]+$", rule.BusinessTerm));
    }

    public sealed class Constructor
    {
        [Fact]
        public void Refuses_A_Rule_Listed_Twice()
        {
            var rule = new RuleDefinition("BR-01", "Group", "Standard", "BT-24", FindingSeverity.Fatal, null, null, "Message", new HashSet<RuleSet>());

            Assert.Throws<ArgumentException>(() => new RuleCatalog([rule, rule]));
        }
    }

    public sealed class MessageIn
    {
        private static readonly RuleDefinition Rule = new("BR-99", "Group", "Standard", null, FindingSeverity.Fatal, null, null, "Message", new HashSet<RuleSet>())
        {
            MessageInCii = "Message in CII",
        };

        [Fact]
        public void Gives_The_Message_Of_Cii_In_Cii() => Assert.Equal("Message in CII", Rule.MessageIn(InvoiceSyntax.Cii));

        [Fact]
        public void Gives_The_Rule_s_Own_Message_In_Ubl() => Assert.Equal("Message", Rule.MessageIn(InvoiceSyntax.UblCreditNote));

        [Fact]
        public void Falls_Back_To_The_Rule_s_Own_Message_Without_One_Of_Cii() =>
            Assert.Equal("Message", (Rule with { MessageInCii = null }).MessageIn(InvoiceSyntax.Cii));
    }

    public sealed class SeverityIn
    {
        private static readonly RuleDefinition Rule = new("BR-99", "Group", "Standard", null, FindingSeverity.Fatal, FindingSeverity.Warning, null, "Message", new HashSet<RuleSet> { RuleSet.XRechnung })
        {
            Overrides = [new SeverityOverride(RuleSet.XRechnung, Syntax: null, FindingSeverity.Information, "Reason")],
        };

        [Fact]
        public void Prefers_An_Override_Of_The_Rule_Set_To_The_Severity_Of_The_Syntax() =>
            Assert.Equal(FindingSeverity.Information, Rule.SeverityIn(InvoiceSyntax.UblInvoice, RuleSet.XRechnung));

        [Fact]
        public void Falls_Back_To_The_Severity_Of_The_Syntax_Under_Another_Rule_Set() =>
            Assert.Equal(FindingSeverity.Warning, Rule.SeverityIn(InvoiceSyntax.UblInvoice, RuleSet.En16931));

        [Fact]
        public void Falls_Back_To_The_Rule_s_Own_Severity() =>
            Assert.Equal(FindingSeverity.Fatal, Rule.SeverityIn(InvoiceSyntax.Cii, RuleSet.En16931));
    }
}
