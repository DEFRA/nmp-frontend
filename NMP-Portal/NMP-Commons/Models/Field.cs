using NMP.Commons.Resources;
using System.ComponentModel.DataAnnotations;
namespace NMP.Commons.Models;
public class Field
{
    public int? ID { get; set; }
    public int? SoilTypeID { get; set; }
    public int? NVZProgrammeID { get; set; }

    [Display(ResourceType = typeof(Resource), Name = nameof(Resource.lblFieldName))]
    [StringLength(50, ErrorMessageResourceType = typeof(Resource), ErrorMessageResourceName = nameof(Resource.MsgFieldNameMaxLengthValidation))]
    public string? Name { get; set; } = string.Empty;

    [StringLength(14, ErrorMessageResourceType = typeof(Resource), ErrorMessageResourceName = nameof(Resource.MsgLandParcelIdMinMaxValidation))]
    [Display(ResourceType = typeof(Resource), Name = nameof(Resource.lblLandParcelID))]
    [RegularExpression(@"^[A-Za-z]{2}/\d{5}/\d{5}$",
    ErrorMessageResourceType = typeof(Resource), ErrorMessageResourceName = nameof(Resource.MsgLPIDNumberFormatError))]

    public string? LPIDNumber { get; set; }

    [StringLength(4, ErrorMessageResourceType = typeof(Resource), ErrorMessageResourceName = nameof(Resource.MsgNationalGridReferenceMinMaxValidation))]
    [Display(ResourceType = typeof(Resource), Name = nameof(Resource.lblNationalGridReference))]
    public string? NationalGridReference { get; set; }

    [Display(ResourceType = typeof(Resource), Name = nameof(Resource.lblOtherReference))]
    public string? OtherReference { get; set; }

    [Range(0d, 9999d,
    ErrorMessageResourceType = typeof(Resource),
    ErrorMessageResourceName = nameof(Resource.MsgEnterAValueBetweenZeroAndDoubleNineDoubleNine))]
    [RegularExpression("^\\d+(\\.\\d{0,2})?$", ErrorMessageResourceType = typeof(Resource), ErrorMessageResourceName = nameof(Resource.MsgTotalAreaShouldNotMoreThanTwoDecimal))]
    public decimal? TotalArea { get; set; }
    [Range(0d, 9999d,
    ErrorMessageResourceType = typeof(Resource),
    ErrorMessageResourceName = nameof(Resource.MsgEnterAValueBetweenZeroAndDoubleNineDoubleNine))]
    [RegularExpression("^\\d+(\\.\\d{0,2})?$", ErrorMessageResourceType = typeof(Resource), ErrorMessageResourceName = nameof(Resource.MsgCroppedAreaShouldNotMoreThanTwoDecimal))]
    public decimal? CroppedArea { get; set; }
    [Range(0d, 9999d,
    ErrorMessageResourceType = typeof(Resource),
    ErrorMessageResourceName = nameof(Resource.MsgEnterAValueBetweenZeroAndDoubleNineDoubleNine))]
    [RegularExpression("^\\d+(\\.\\d{0,2})?$", ErrorMessageResourceType = typeof(Resource), ErrorMessageResourceName = nameof(Resource.MsgManureNonSpreadingAreaNotMoreThanTwoDecimal))]
    public decimal? ManureNonSpreadingArea { get; set; }
    public bool? SoilReleasingClay { get; set; }
    public bool? SoilOverChalk { get; set; }
    public bool? IsWithinNVZ { get; set; }
    public bool? IsAbove300SeaLevel { get; set; }
    public bool IsActive { get; set; }
    public int? PscIndexID { get; set; }
    public DateTime? CreatedOn { get; set; }
    public int? CreatedByID { get; set; }
    public DateTime? ModifiedOn { get; set; }
    public int? ModifiedByID { get; set; }
    public string? EncryptedFieldId { get; set; }

}
