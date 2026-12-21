using Humanizer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Newtonsoft.Json.Linq;
using NMP.Application;
using NMP.Businesses;
using NMP.Commons.Enums;
using NMP.Commons.Helpers;
using NMP.Commons.Models;
using NMP.Commons.Resources;
using NMP.Commons.ServiceResponses;
using NMP.Commons.ViewModels;
using NMP.Portal.Helpers;
using NuGet.Packaging.Signing;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Net;
using System.Reflection;
using System.Threading.Tasks;
using static Microsoft.ApplicationInsights.MetricDimensionNames.TelemetryContext;
using Error = NMP.Commons.ServiceResponses.Error;
namespace NMP.Portal.Controllers;

[Authorize]
public class FieldController(ILogger<FieldController> logger, IDataProtectionProvider dataProtectionProvider, ISoilAnalysisLogic soilAnalysisLogic,
     IFieldLogicDependencies logicDependencies) : Controller
{
    private readonly ILogger<FieldController> _logger = logger;
    private readonly IDataProtector _farmDataProtector = dataProtectionProvider.CreateProtector("NMP.Portal.Controllers.FarmController");
    private readonly IDataProtector _fieldDataProtector = dataProtectionProvider.CreateProtector("NMP.Portal.Controllers.FieldController");
    private readonly IDataProtector _soilAnalysisDataProtector = dataProtectionProvider.CreateProtector("NMP.Portal.Controllers.SoilAnalysisController");
    private readonly IFarmLogic _farmLogic = logicDependencies.FarmLogic;
    private readonly IFieldLogic _fieldLogic = logicDependencies.FieldLogic;
    private readonly ISoilLogic _soilService = logicDependencies.SoilLogic;
    private readonly ICropLogic _cropLogic = logicDependencies.CropLogic;
    private readonly ISoilAnalysisLogic _soilAnalysisLogic = soilAnalysisLogic;
    private readonly IPreviousCroppingLogic _previousCroppingLogic = logicDependencies.PreviousCroppingLogic;
    private const string _checkAnswerActionName = "CheckAnswer";
    private const string _updateFieldActionName = "UpdateField";
    private const string _farmSummaryActionName = "FarmSummary";
    private const string _addFieldActionName = "AddField";
    private const string _recentSoilAnalysisQuestion = "RecentSoilAnalysisQuestion";
    private const string _addFieldErrorTempData = "AddFieldError";
    private const string _errorTempData = "Error";
    private const string _manureNonSpreadingAreaModelStateKey = "ManureNonSpreadingArea";
    private const string _croppedAreaModelStateKey = "CroppedArea";
    private const string _totalAreaModelStateKey = "TotalArea";
    private const string _elevationFieldActionName = "ElevationField";
    private const string _cropGroupsActionName = "CropGroups";
    private const string _cropTypesActionName = "CropTypes";
    private const string _lastHarvestYearActionName = "LastHarvestYear";
    private const string _stringFormat = "{0} {1}";
    private readonly IFarmsNvzLogic _farmsNvzLogic = logicDependencies.FarmsNvzLogic;
    private const string _potassiumIndexValue = "PotassiumIndexValue";
    private const string _magnesiumIndexValue = "SoilAnalyses.MagnesiumIndex";
    private const string _phosphorusIndexValue = "SoilAnalyses.PhosphorusIndex"; //FieldData
    private const string _soilAnalysesMagnesiumValue = "SoilAnalyses.Magnesium";
    private const string _soilAnalysesPhosphorusValue = "SoilAnalyses.Phosphorus";
    private const string _soilAnalysesPotassiumValue = "SoilAnalyses.Potassium";
    private const string _manageFarmFieldsActionName = "ManageFarmFields";
    private const string _fieldDataBeforeUpdateKey = "FieldDataBeforeUpdate";
    private const string _fieldDataKey = "FieldData";
    private const string _fieldRemoveKey = "FieldRemove";
    private const string _fieldKey = "Field";
    private const string _organicMatterPercentageKey = "SoilAnalyses.OrganicMatterPercentage";

    private const string _potassiumKey = "SoilAnalyses.Potassium";
    private const string _magnesiumKey = "SoilAnalyses.Magnesium";
    public async Task<IActionResult> Index()
    {
        _logger.LogTrace("Field Controller : Index() action called");
        return await Task.FromResult(View());
    }
    public IActionResult RedirectToDashboard()
    {
        return RedirectToAction("Index", "Dashboard", new { area = "" });
    }
    private void BindNMPTFarmIdAndNameForNavigation(FieldViewModel? model)
    {

        ViewBag.NMPTFarmId = model?.EncryptedFarmId;
        ViewBag.NMPTFarmName = model?.FarmName;
        ViewBag.SessionId = model?.SessionId;

    }

    public async Task<IActionResult> CreateFieldCancel(string id, string? q, Guid sessionId)
    {
        _logger.LogTrace("Field Controller : CreateFieldCancel({Id}) action called", id);
        if (string.IsNullOrWhiteSpace(q))
        {
            _fieldLogic.RemoveFieldDataFromSession(sessionId);
            return await Task.FromResult(RedirectToAction(_farmSummaryActionName, "Farm", new { Id = id, sessionId = sessionId }));
        }
        else
        {
            FieldViewModel? model = _fieldLogic.LoadFieldDataFromSession(sessionId);

            if (model != null)
            {
                BindNMPTFarmIdAndNameForNavigation(model);
                _fieldLogic.RemoveFieldDataFromSession(sessionId);

                if (!string.IsNullOrWhiteSpace(model.EncryptedFieldId) && !string.IsNullOrWhiteSpace(model.EncryptedFarmId))
                {
                    return RedirectToAction("FieldSoilAnalysisDetail", _fieldKey, new { farmId = model.EncryptedFarmId, fieldId = model.EncryptedFieldId });
                }

                return await Task.FromResult(RedirectToAction(_farmSummaryActionName, "Farm", new { Id = id, sessionId = sessionId }));
            }
            else
            {
                _fieldLogic.RemoveFieldDataFromSession(sessionId);
                return await Task.FromResult(RedirectToAction(_farmSummaryActionName, "Farm", new { Id = id, sessionId = sessionId }));
            }
        }
    }

    public async Task<IActionResult> BackActionForAddField(string id, Guid sessionId)
    {
        _logger.LogTrace("Field Controller : BackActionForAddField({Id}) action called", id);
        FieldViewModel? model = _fieldLogic.LoadFieldDataFromSession(sessionId);

        try
        {
            int farmID = Convert.ToInt32(_farmDataProtector.Unprotect(id));
            int fieldCount = await _fieldLogic.FetchFieldCountByFarmIdAsync(Convert.ToInt32(farmID));
            if (model == null)
            {
                _fieldLogic.RemoveFieldDataFromSession(sessionId);
                return await Task.FromResult(RedirectToAction(_farmSummaryActionName, "Farm", new { id = id, sessionId = sessionId }));
            }
            else
            {
                (bool flowControl, IActionResult? value) = await BackRedirectForAddField(id, sessionId, model, fieldCount);
                if (!flowControl && value != null)
                {
                    return value;
                }
            }
            _fieldLogic.RemoveFieldDataFromSession(sessionId);
            return await Task.FromResult(RedirectToAction(_farmSummaryActionName, "Farm", new { id = id, sessionId = sessionId }));
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Field Controller : Exception in BackActionForAddField() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData[_addFieldErrorTempData] = ex.Message;
            return await Task.FromResult(View(_addFieldActionName, model));
        }
    }

    private async Task<(bool flowControl, IActionResult? value)> BackRedirectForAddField(string id, Guid sessionId, FieldViewModel model, int fieldCount)
    {
        if (model.IsCheckAnswer)
        {
            return (flowControl: false, value: await Task.FromResult(RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId })));
        }
        else if (!string.IsNullOrWhiteSpace(model.EncryptedIsUpdate) && !string.IsNullOrWhiteSpace(model.EncryptedFieldId))
        {
            return (flowControl: false, value: await Task.FromResult(RedirectToAction(_updateFieldActionName, new
            {
                fieldId = model.EncryptedFieldId,
                farmId = model.EncryptedFarmId,
                sessionId = sessionId
            })));
        }
        else if (HttpContext.Session.Keys.Contains("ReportData"))
        {
            ReportViewModel? reportViewModel = HttpContext.Session.GetObjectFromJson<ReportViewModel>("ReportData");
            if (reportViewModel != null)
            {
                _fieldLogic.RemoveFieldDataFromSession(sessionId);
                return (flowControl: false, value: await Task.FromResult(RedirectToAction("ExportFieldsOrCropType", "Report")));
            }

            return (flowControl: false, value: await Task.FromResult(RedirectToAction(_farmSummaryActionName, "Farm", new { id = id, sessionId = sessionId })));
        }
        else if (model.HarvestYear != null && (!string.IsNullOrWhiteSpace(model.EncryptedHarvestYear)))
        {
            _fieldLogic.RemoveFieldDataFromSession(sessionId);
            return (flowControl: false, value: await Task.FromResult(RedirectToAction("HarvestYearOverview", "Crop", new
            {
                id = model.EncryptedFarmId,
                year = model.EncryptedHarvestYear,
                sessionId = sessionId
            })));
        }
        else if (fieldCount > 0)
        {
            if (model.CopyExistingField != null && model.CopyExistingField.Value)
            {
                return (flowControl: false, value: await Task.FromResult(RedirectToAction("CopyFields", _fieldKey, new { sessionId = sessionId })));
            }
            else
            {
                return (flowControl: false, value: await Task.FromResult(RedirectToAction("CopyExistingField", _fieldKey, new { sessionId = sessionId })));
            }
        }

        return (flowControl: true, value: null);
    }

    /// <summary>
    /// Add new field on farm
    /// </summary>
    /// <param name="q">Encrypted FarmId</param>
    /// <param name="r">Encrypted Year</param>
    /// <returns></returns>
    [HttpGet]
    public async Task<IActionResult> AddField(string q, string? r, Guid sessionId)
    {
        _logger.LogTrace("Field Controller : AddField({Q}) action called", q);
        FieldViewModel? model = null;
        if (sessionId == Guid.Empty)
        {
            model = new FieldViewModel();
            sessionId = model.SessionId;
        }
        Error? error = null;
        if (!string.IsNullOrEmpty(q))
        {
            model = _fieldLogic.LoadFieldDataFromSession(sessionId) ?? new FieldViewModel();
            model.FarmID = Convert.ToInt32(_farmDataProtector.Unprotect(q));
            model.EncryptedFarmId = q;
            model.SessionId = sessionId;
            (FarmResponse? farm, error) = await _farmLogic.FetchFarmByIdAsync(model.FarmID);
            if (farm != null)
            {
                model.FarmRB209CountryID = farm.RB209CountryID;
                model.FarmName = farm.Name;
                model.IsWithinNVZForFarm = farm.NVZFields == (int)NMP.Commons.Enums.NvzFields.SomeFieldsInNVZ;
                model.IsAbove300SeaLevelForFarm = farm.FieldsAbove300SeaLevel == (int)NMP.Commons.Enums.NvzFields.SomeFieldsInNVZ;
            }
            _fieldLogic.SetFieldDataToSession(model);
        }
        if (!string.IsNullOrWhiteSpace(r) && model != null)
        {
            model.EncryptedHarvestYear = r;
            model.HarvestYear = Convert.ToInt32(_farmDataProtector.Unprotect(r));
            _fieldLogic.SetFieldDataToSession(model);
        }

        model = _fieldLogic.LoadFieldDataFromSession(sessionId);
        BindNMPTFarmIdAndNameForNavigation(model);
        try
        {
            if (string.IsNullOrWhiteSpace(q) && model == null)
            {
                _logger.LogTrace("Field Controller : AddField() action : Farm Id is null or empty");
                return Functions.RedirectToErrorHandler((int)HttpStatusCode.BadRequest);
            }
            return View(model);
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Field Controller : Exception in BackActionForAddField() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData[_errorTempData] = string.Concat(error?.Message == null ? "" : error.Message, ex.Message);
            return RedirectToAction(_farmSummaryActionName, "Farm", new { id = q, sessionId = sessionId });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddField(FieldViewModel model)
    {
        _logger.LogTrace("Field Controller : AddField() action called");
        await ValidateField(model);

        BindNMPTFarmIdAndNameForNavigation(model);
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        _fieldLogic.SetFieldDataToSession(model);

        if (model.IsCheckAnswer)
        {
            return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
        }

        if (!string.IsNullOrWhiteSpace(model.EncryptedIsUpdate))
        {
            return RedirectToAction(_updateFieldActionName, new { sessionId = model.SessionId });
        }

        if (model.CopyExistingField != null && (model.CopyExistingField.Value))
        {
            Error? error = null;
            (FieldResponse? fieldResponse, error) = await _fieldLogic.FetchFieldSoilAnalysisAndSnsById(model.ID.Value);

            if (fieldResponse != null && error == null)
            {
                model.NationalGridReference = fieldResponse.Field.NationalGridReference;
                model.OtherReference = fieldResponse.Field.OtherReference;
                model.TotalArea = fieldResponse.Field.TotalArea;
                model.CroppedArea = fieldResponse.Field.CroppedArea;
                model.LPIDNumber = fieldResponse.Field.LPIDNumber;
                model.ManureNonSpreadingArea = fieldResponse.Field.ManureNonSpreadingArea;
                model.NVZProgrammeID = fieldResponse.Field.NVZProgrammeID;
                model.IsWithinNVZ = fieldResponse.Field.IsWithinNVZ;
                model.IsAbove300SeaLevel = fieldResponse.Field.IsAbove300SeaLevel;
                model.SoilReleasingClay = fieldResponse.Field.SoilReleasingClay;
                model.SoilOverChalk = fieldResponse.Field.SoilOverChalk;
                model.SoilTypeID = fieldResponse.Field.SoilTypeID;
                model.NVZProgrammeID = fieldResponse.Field.NVZProgrammeID;
                model.PscIndexID = fieldResponse.Field.PscIndexID;
                List<SoilTypesResponse> soilTypes = await _fieldLogic.FetchSoilTypes();
                SoilTypesResponse? soilType = soilTypes.FirstOrDefault(x => x.SoilTypeId == model.SoilTypeID);

                if (soilType != null && soilType.KReleasingClay)
                {
                    model.IsSoilReleasingClay = true;
                }
                else
                {
                    model.IsSoilReleasingClay = false;
                }

                model.SoilType = soilType?.SoilType;
                _fieldLogic.SetFieldDataToSession(model);
            }
            else
            {
                TempData[_addFieldErrorTempData] = error.Message;
                return View(_addFieldActionName, model);
            }

            return RedirectToAction(_recentSoilAnalysisQuestion, new { sessionId = model.SessionId });
        }

        if (model.FarmRB209CountryID == (int)NMP.Commons.Enums.RB209Country.Scotland)
        {
            return RedirectToAction("LPIDNumber", new { sessionId = model.SessionId });
        }
        return RedirectToAction("FieldMeasurements", new { sessionId = model.SessionId });
    }

    private async Task ValidateField(FieldViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Name))
        {
            ModelState.AddModelError("Name", Resource.MsgEnterTheFieldName);
        }
        else
        {
            bool isFieldAlreadyexist = await _fieldLogic.IsFieldExistAsync(model.FarmID, model.Name, string.IsNullOrWhiteSpace(model.EncryptedFieldId) ? null : model.ID);
            if (isFieldAlreadyexist)
            {
                ModelState.AddModelError("Name", Resource.MsgFieldAlreadyExist);
            }
        }
    }


    [HttpGet]
    public IActionResult FieldMeasurements(Guid sessionId)
    {
        _logger.LogTrace("Field Controller : FieldMeasurements() action called");
        FieldViewModel? model = _fieldLogic.LoadFieldDataFromSession(sessionId);
        if (model == null)
        {
            _logger.LogTrace("Field Controller : FieldMeasurements() action : Field data is not available in session");
            return RedirectToDashboard();
        }

        BindNMPTFarmIdAndNameForNavigation(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> FieldMeasurements(FieldViewModel field)
    {
        _logger.LogTrace("Field Controller : FieldMeasurements() post action called");
        ValidateFieldMeasurements(field);

        BindNMPTFarmIdAndNameForNavigation(field);
        if (!ModelState.IsValid)
        {
            return View(field);
        }

        if (!(field.CroppedArea.HasValue) && !(field.ManureNonSpreadingArea.HasValue))
        {
            field.CroppedArea = field.TotalArea;
        }

        if ((!field.CroppedArea.HasValue) && (field.ManureNonSpreadingArea.HasValue) && field.ManureNonSpreadingArea > 0)
        {
            field.CroppedArea = field.TotalArea - field.ManureNonSpreadingArea;
        }

        string farmId = _farmDataProtector.Unprotect(field.EncryptedFarmId);
        (FarmResponse? farm, _) = await _farmLogic.FetchFarmByIdAsync(Convert.ToInt32(farmId));
        if (farm != null)
        {
            field.IsWithinNVZForFarm = farm.NVZFields == (int)NMP.Commons.Enums.NvzFields.SomeFieldsInNVZ;
            field.IsAbove300SeaLevelForFarm = farm.FieldsAbove300SeaLevel == (int)NMP.Commons.Enums.NvzFields.SomeFieldsInNVZ;
        }
        _fieldLogic.SetFieldDataToSession(field);

        if (field.IsCheckAnswer)
        {
            return RedirectToAction(_checkAnswerActionName, new { sessionId = field.SessionId });
        }

        if (!string.IsNullOrWhiteSpace(field.EncryptedIsUpdate))
        {
            return RedirectToAction(_updateFieldActionName, new { sessionId = field.SessionId });
        }

        return RedirectToAction("NVZField", new { sessionId = field.SessionId });
    }

    private void ValidateFieldMeasurements(FieldViewModel field)
    {
        ValidateTotalArea(field);
        ValidateCroppedArea(field);
        ValidateManureNonSpreadingArea(field);
    }

    // Model binding fails (value becomes null with a generic message) when the input is not a valid decimal.
    // Numeric input that is simply too large gets the range message; anything else gets the numbers-only message.
    private void ReplaceAreaBindingError(string key, decimal? value)
    {
        if (value.HasValue || !ModelState.TryGetValue(key, out var entry) || entry.Errors.Count == 0)
        {
            return;
        }

        string? rawValue = entry.AttemptedValue;
        if (string.IsNullOrWhiteSpace(rawValue))
        {
            return;
        }

        entry.Errors.Clear();
        if (double.TryParse(rawValue, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.CurrentCulture, out _))
        {
            entry.Errors.Add(Resource.MsgEnterAValueBetweenZeroAndDoubleNineDoubleNine);
        }
        else
        {
            entry.Errors.Add(string.Format(Resource.MsgEnterDataOnlyInNumber, Resource.lblArea));
        }
    }

    private bool HasModelStateError(string key)
    {
        return ModelState.TryGetValue(key, out var entry) && entry.Errors.Count > 0;
    }

    private void ValidateManureNonSpreadingArea(FieldViewModel field)
    {
        ReplaceAreaBindingError(_manureNonSpreadingAreaModelStateKey, field.ManureNonSpreadingArea);

        if (field.ManureNonSpreadingArea > field.TotalArea)
        {
            ModelState.AddModelError(_manureNonSpreadingAreaModelStateKey, Resource.MsgManureNonSpreadingAreaIsGreaterThanTotalArea);
        }
    }

    private void ValidateCroppedArea(FieldViewModel field)
    {
        ReplaceAreaBindingError(_croppedAreaModelStateKey, field.CroppedArea);

        if ((field.CroppedArea == null || field.CroppedArea == 0) && !HasModelStateError(_croppedAreaModelStateKey))
        {
            ModelState.AddModelError(_croppedAreaModelStateKey, Resource.MsgEnterTheCroppedArea);
        }

        if (field.CroppedArea > field.TotalArea)
        {
            ModelState.AddModelError(_croppedAreaModelStateKey, Resource.MsgCroppedAreaIsGreaterThanTotalArea);
        }

    }

    private void ValidateTotalArea(FieldViewModel field)
    {
        ReplaceAreaBindingError(_totalAreaModelStateKey, field.TotalArea);

        if ((field.TotalArea == null || field.TotalArea == 0) && !HasModelStateError(_totalAreaModelStateKey))
        {
            ModelState.AddModelError(_totalAreaModelStateKey, Resource.MsgEnterTotalFieldArea);
        }


    }


    [HttpGet]
    public async Task<IActionResult> NVZField(Guid sessionId)
    {
        _logger.LogTrace("Field Controller : NVZField() action called");
        FieldViewModel? model = _fieldLogic.LoadFieldDataFromSession(sessionId);

        if (model == null)
        {
            _logger.LogTrace("Field Controller : NVZField() action : Field data is not available in session");
            return RedirectToDashboard();
        }

        BindNMPTFarmIdAndNameForNavigation(model);
        if (model.IsWithinNVZForFarm.HasValue && model.IsWithinNVZForFarm.Value)
        {
            return View(model);
        }

        _fieldLogic.SetFieldDataToSession(model);
        var result = await HandleNvzLogicAsync(model);

        if (result != null)
        {
            return result;
        }
        _fieldLogic.SetFieldDataToSession(model);
        return RedirectToAction(_elevationFieldActionName, new { sessionId = model.SessionId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> NVZField(FieldViewModel model)
    {
        _logger.LogTrace("Field Controller : NVZField() post action called");

        if (model.IsWithinNVZ == null)
        {
            ModelState.AddModelError("IsWithinNVZ", Resource.MsgSelectAnOptionBeforeContinuing);
        }
        BindNMPTFarmIdAndNameForNavigation(model);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (model.IsWithinNVZ.HasValue && !model.IsWithinNVZ.Value)
        {
            model.IsNVZProgrammeNeedToShow = false;
            model.NVZProgrammeID = (int)NMP.Commons.Enums.NvzProgram.NotInNVZ;
        }
        _fieldLogic.SetFieldDataToSession(model);

        if (model.IsCheckAnswer)
        {
            return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
        }

        if (!string.IsNullOrWhiteSpace(model.EncryptedIsUpdate))
        {
            return RedirectToAction(_updateFieldActionName, new { sessionId = model.SessionId });
        }

        if ((model.IsWithinNVZ.HasValue && model.IsWithinNVZ.Value) && model.FarmRB209CountryID == (int)NMP.Commons.Enums.FarmCountry.Scotland)
        {
            int farmNvzListCount = await BindNitrateVulnerableZones(model);
            if (farmNvzListCount > 1)
            {
                return RedirectToAction("NitrateVulnerableZones", new { sessionId = model.SessionId });
            }
        }

        _fieldLogic.SetFieldDataToSession(model);

        return RedirectToAction(_elevationFieldActionName, new { sessionId = model.SessionId });

    }
    private async Task<IActionResult?> HandleNvzLogicAsync(FieldViewModel model)
    {
        string farmId = _farmDataProtector.Unprotect(model.EncryptedFarmId);
        (FarmResponse? farm, _) = await _farmLogic.FetchFarmByIdAsync(Convert.ToInt32(farmId));

        if (farm != null && farm.NVZFields.HasValue)
        {
            model.IsWithinNVZ = Convert.ToBoolean(farm.NVZFields);

            if (model.FarmRB209CountryID == (int)NMP.Commons.Enums.RB209Country.Scotland)
            {
                if (farm.NVZFields.Value == (int)NMP.Commons.Enums.NvzFields.AllFieldsInNVZ)
                {
                    int farmNvzListCount = await BindNitrateVulnerableZones(model);

                    if (farmNvzListCount > 1)
                    {
                        model.IsNVZProgrammeNeedToShow = true;
                        _fieldLogic.SetFieldDataToSession(model);
                        return RedirectToAction("NitrateVulnerableZones", new { sessionId = model.SessionId });
                    }
                }
                else
                {
                    model.IsNVZProgrammeNeedToShow = false;
                    model.NVZProgrammeID = (int)NMP.Commons.Enums.NvzProgram.NotInNVZ;
                }
            }
        }

        return null;
    }
    private async Task<int> BindNitrateVulnerableZones(FieldViewModel model)
    {

        (List<FarmsNvz> farmsNvzList, Error? error) = await _farmsNvzLogic.FetchFarmNVZByID(model.FarmID);
        if (error == null && farmsNvzList.Any())
        {
            if (farmsNvzList.Count == 1)
            {
                if (model.IsWithinNVZ.HasValue && (model.IsWithinNVZ.Value))
                {
                    model.NVZProgrammeID = farmsNvzList[0].NVZProgrammeID;
                }
                _fieldLogic.SetFieldDataToSession(model);
                return farmsNvzList.Count;
            }
            else
            {
                ViewBag.FarmsNvzList = farmsNvzList.OrderBy(x => x.NVZProgrammeName);
                return farmsNvzList.Count;
            }
        }
        return farmsNvzList.Count;
    }

    [HttpGet]
    public async Task<IActionResult> ElevationField(Guid sessionId)
    {
        _logger.LogTrace("Field Controller : ElevationField() action called");
        FieldViewModel? model = _fieldLogic.LoadFieldDataFromSession(sessionId);

        if (model == null)
        {
            _logger.LogTrace("Field Controller : ElevationField() action : Field data is not available in session");
            return RedirectToDashboard();
        }
        BindNMPTFarmIdAndNameForNavigation(model);

        if (model.IsAbove300SeaLevelForFarm.HasValue && model.IsAbove300SeaLevelForFarm.Value)
        {
            return View(model);
        }

        string farmId = _farmDataProtector.Unprotect(model.EncryptedFarmId);
        (FarmResponse? farm, _) = await _farmLogic.FetchFarmByIdAsync(Convert.ToInt32(farmId));
        if (farm != null)
        {
            model.IsAbove300SeaLevel = Convert.ToBoolean(farm.FieldsAbove300SeaLevel);
        }
        _fieldLogic.SetFieldDataToSession(model);
        return RedirectToAction("SoilType", new { sessionId = model.SessionId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ElevationField(FieldViewModel field)
    {
        _logger.LogTrace("Field Controller : ElevationField() post action called");

        if (field.IsAbove300SeaLevel == null)
        {
            ModelState.AddModelError("IsAbove300SeaLevel", Resource.MsgSelectAnOptionBeforeContinuing);
        }
        BindNMPTFarmIdAndNameForNavigation(field);

        if (!ModelState.IsValid)
        {
            return View(field);
        }

        _fieldLogic.SetFieldDataToSession(field);

        if (field.IsCheckAnswer)
        {
            return RedirectToAction(_checkAnswerActionName, new { sessionId = field.SessionId });
        }

        if (!string.IsNullOrWhiteSpace(field.EncryptedIsUpdate))
        {
            return RedirectToAction(_updateFieldActionName, new { sessionId = field.SessionId });
        }

        return RedirectToAction("SoilType", new { sessionId = field.SessionId });
    }

    [HttpGet]
    public async Task<IActionResult> SoilType(Guid sessionId)
    {
        _logger.LogTrace("Field Controller : SoilType() action called");
        FieldViewModel? model = _fieldLogic.LoadFieldDataFromSession(sessionId);

        try
        {
            if (model == null)
            {
                _logger.LogTrace("Field Controller : SoilType() action : Field data is not available in session");
                return RedirectToDashboard();
            }
            BindNMPTFarmIdAndNameForNavigation(model);

            if (model.FarmRB209CountryID.HasValue)
            {
                ViewBag.SoilTypesList = await _fieldLogic.FetchSoilTypesByRB209CountryId(model.FarmRB209CountryID.Value);
            }
            if (ViewBag.SoilTypesList == null && ((List<SoilTypesResponse>)ViewBag.SoilTypesList).Count > 0)
            {
                ViewBag.SoilTypeError = Resource.MsgServiceNotAvailable;
                return RedirectToAction(_elevationFieldActionName, new { sessionId = model.SessionId });
            }

            return View(model);
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Field Controller : Exception in SoilType() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData[_errorTempData] = ex.Message;
            return RedirectToAction(_elevationFieldActionName, new { sessionId = sessionId });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SoilType(FieldViewModel model)
    {
        _logger.LogTrace("Field Controller : SoilType() post action called");

        try
        {
            if (model.SoilTypeID == null)
            {
                ModelState.AddModelError("SoilTypeID", string.Format(Resource.MsgSelectANameOfFieldBeforeContinuing, Resource.lblSoilType.ToLower()));
            }
            BindNMPTFarmIdAndNameForNavigation(model);

            List<SoilTypesResponse> soilTypes = new List<SoilTypesResponse>();
            if (model.FarmRB209CountryID.HasValue)
            {
                soilTypes = await _fieldLogic.FetchSoilTypesByRB209CountryId(model.FarmRB209CountryID.Value);
            }
            if (!ModelState.IsValid)
            {
                ViewBag.SoilTypesList = soilTypes;
                return View(model);
            }

            SoilTypesResponse? soilType = soilTypes.FirstOrDefault(x => x.SoilTypeId == model.SoilTypeID);
            model.SoilType = soilType?.SoilType;
            bool isSoilTypeChange = false;
            FieldViewModel? fieldData = _fieldLogic.LoadFieldDataFromSession(model.SessionId);

            if (fieldData == null)
            {
                _logger.LogTrace("Field Controller : SoilType() post action : Field data is not available in session");
                return RedirectToDashboard();
            }

            if (fieldData.SoilTypeID != (int)NMP.Commons.Enums.SoilTypeEngland.DeepClayey &&
                model.SoilTypeID == (int)NMP.Commons.Enums.SoilTypeEngland.DeepClayey)
            {
                isSoilTypeChange = true;
            }

            _fieldLogic.SetFieldDataToSession(model);

            if (model.SoilTypeID == (int)NMP.Commons.Enums.SoilTypeEngland.Shallow)
            {
                return RedirectToAction("SoilOverChalk", new { sessionId = model.SessionId });
            }

            if (model.IsCheckAnswer && (!isSoilTypeChange))
            {
                model.IsSoilReleasingClay = false;
                model.SoilReleasingClay = null;
                _fieldLogic.SetFieldDataToSession(model);
                return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
            }

            if (soilType != null && soilType.KReleasingClay)
            {
                model.IsSoilReleasingClay = true;
                _fieldLogic.SetFieldDataToSession(model);
                return RedirectToAction("SoilReleasingClay", new { sessionId = model.SessionId });
            }

            model.SoilReleasingClay = null;
            model.IsSoilReleasingClay = false;
            _fieldLogic.SetFieldDataToSession(model);

            if (!string.IsNullOrWhiteSpace(model.EncryptedIsUpdate))
            {
                return RedirectToAction(_updateFieldActionName, new { sessionId = model.SessionId });
            }
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Field Controller : Exception in SoilType() post action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData[_errorTempData] = ex.Message;
            return View(model);
        }

        if (model.FarmRB209CountryID.HasValue && model.FarmRB209CountryID.Value == (int)NMP.Commons.Enums.RB209Country.Scotland)
        {
            return RedirectToAction("PscIndex", new { sessionId = model.SessionId });
        }
        return RedirectToAction(_recentSoilAnalysisQuestion, new { sessionId = model.SessionId });
    }

    [HttpGet]
    public IActionResult SoilReleasingClay(Guid sessionId)
    {
        _logger.LogTrace("Field Controller : SoilReleasingClay() action called");
        FieldViewModel? model = _fieldLogic.LoadFieldDataFromSession(sessionId);
        if (model == null)
        {
            _logger.LogTrace("Field Controller : SoilReleasingClay() action : Field data is not available in session");
            return RedirectToDashboard();
        }
        BindNMPTFarmIdAndNameForNavigation(model);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SoilReleasingClay(FieldViewModel field)
    {
        _logger.LogTrace("Field Controller : SoilReleasingClay() post action called");

        if (field.SoilReleasingClay == null)
        {
            ModelState.AddModelError("SoilReleasingClay", Resource.MsgSelectAnOptionBeforeContinuing);
        }

        field.IsSoilReleasingClay = true;

        BindNMPTFarmIdAndNameForNavigation(field);
        if (!ModelState.IsValid)
        {
            return View(field);
        }

        List<SoilTypesResponse> soilTypes = new List<SoilTypesResponse>();
        if (field.FarmRB209CountryID.HasValue)
        {
            soilTypes = await _fieldLogic.FetchSoilTypesByRB209CountryId(field.FarmRB209CountryID.Value);
        }
        var soilType = soilTypes?.FirstOrDefault(x => x.SoilTypeId == field.SoilTypeID);
        if (soilType != null && !soilType.KReleasingClay)
        {
            field.SoilReleasingClay = false;
        }

        _fieldLogic.SetFieldDataToSession(field);

        if (field.IsCheckAnswer && (!field.IsRecentSoilAnalysisQuestionChange))
        {
            return RedirectToAction(_checkAnswerActionName, new { sessionId = field.SessionId });
        }

        if (!string.IsNullOrWhiteSpace(field.EncryptedIsUpdate))
        {
            return RedirectToAction(_updateFieldActionName, new { sessionId = field.SessionId });
        }

        return RedirectToAction(_recentSoilAnalysisQuestion, new { sessionId = field.SessionId });
    }

    [HttpGet]
    public IActionResult SulphurDeficient(Guid sessionId)
    {
        _logger.LogTrace("Field Controller : SulphurDeficient() action called");
        FieldViewModel? model = _fieldLogic.LoadFieldDataFromSession(sessionId);
        if (model == null)
        {
            _logger.LogTrace("Field Controller : SulphurDeficient() action : Field data is not available in session");
            return RedirectToDashboard();
        }
        model.IsSoilReleasingClay = false;

        BindNMPTFarmIdAndNameForNavigation(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SulphurDeficient(FieldViewModel model)
    {
        _logger.LogTrace($"Field Controller : SulphurDeficient() action called");
        if (model.SoilAnalyses.SulphurDeficient == null)
        {
            ModelState.AddModelError("SoilAnalyses.SulphurDeficient", Resource.MsgSelectAnOptionBeforeContinuing);
        }
        BindNMPTFarmIdAndNameForNavigation(model);

        if (!ModelState.IsValid)
        {
            return await Task.FromResult(View(model));
        }

        _fieldLogic.SetFieldDataToSession(model);

        if (model.IsCheckAnswer && (!model.IsRecentSoilAnalysisQuestionChange))
        {
            return await Task.FromResult(RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId }));
        }

        return await Task.FromResult(RedirectToAction("SoilDate", new { sessionId = model.SessionId }));
    }

    [HttpGet]
    public async Task<IActionResult> SoilDate(Guid sessionId)
    {
        _logger.LogTrace("Field Controller : SoilDateAndPHLevel() action called");
        FieldViewModel? model = _fieldLogic.LoadFieldDataFromSession(sessionId);
        if (model == null)
        {
            _logger.LogTrace("Field Controller : SoilDateAndPHLevel() action : Field data is not available in session");
            return RedirectToDashboard();
        }

        BindNMPTFarmIdAndNameForNavigation(model);
        return await Task.FromResult(View(model));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult SoilDate(FieldViewModel model)
    {
        _logger.LogTrace($"Field Controller : SoilDateAndPHLevel() post action called");
        if ((!ModelState.IsValid) && ModelState.ContainsKey(Resource.lblSoilAnalysesDate))
        {
            NormalizeDateModelStateErrors();
        }

        BindNMPTFarmIdAndNameForNavigation(model);
        ValidateSoilAnalysisDate(model);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        _fieldLogic.SetFieldDataToSession(model);
        if (model.IsCheckAnswer && (!model.IsRecentSoilAnalysisQuestionChange))
        {
            return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
        }
        if (model.FarmRB209CountryID == (int)NMP.Commons.Enums.RB209Country.Scotland)
        {
            return RedirectToAction("SoilAnalysesMethod", new { sessionId = model.SessionId });
        }

        return RedirectToAction("SoilNutrientValueType", new { sessionId = model.SessionId });
    }

    private void NormalizeDateModelStateErrors()
    {

        var error = ModelState[Resource.lblSoilAnalysesDate]?.Errors.FirstOrDefault()?.ErrorMessage;
        if (string.IsNullOrEmpty(error))
            return;

        var invalidDateMessages = new HashSet<string>
{
    string.Format(Resource.MsgDateMustBeARealDate, Resource.lblTheDate),
    string.Format(Resource.MsgDateMustIncludeAMonth, Resource.lblTheDate),
    string.Format(Resource.MsgDateMustIncludeAMonthAndYear, Resource.lblTheDate),
    string.Format(Resource.MsgDateMustIncludeADayAndYear, Resource.lblTheDate),
    string.Format(Resource.MsgDateMustIncludeAYear, Resource.lblTheDate),
    string.Format(Resource.MsgDateMustIncludeADay, Resource.lblTheDate),
    string.Format(Resource.MsgDateMustIncludeADayAndMonth, Resource.lblTheDate)
};

        if (invalidDateMessages.Contains(error))
        {
            ModelState[Resource.lblSoilAnalysesDate]?.Errors.Clear();
            ModelState[Resource.lblSoilAnalysesDate]?.Errors.Add(Resource.MsgTheDateMustInclude);
        }
    }

    private void ValidateSoilAnalysisDate(FieldViewModel model)
    {
        var date = model.SoilAnalyses.Date;

        if (date == null)
        {
            ModelState.AddModelError(Resource.lblSoilAnalysesDate, Resource.MsgEnterADateBeforeContinuing);
            return;
        }

        if (DateTime.TryParseExact(model.SoilAnalyses.Date.ToString(), "dd-MM-yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
        {
            ModelState.AddModelError(Resource.lblSoilAnalysesDate, Resource.MsgEnterTheDateInNumber);
        }

        if (IsOutOfAllowedRange(date.Value))
        {
            ModelState.AddModelError(Resource.lblSoilAnalysesDate, Resource.lblTheDateCannotBeInTheFuture);
        }
    }

    private static bool IsOutOfAllowedRange(DateTime date)
    {
        var year = date.Year;
        return year < 1601 || date.Date >= DateTime.Now.AddDays(1).Date;
    }

    [HttpGet]
    public Task<IActionResult> SoilNutrientValueType(Guid sessionId)
    {
        _logger.LogTrace("Field Controller : SoilNutrientValueType() action called");
        FieldViewModel? model = _fieldLogic.LoadFieldDataFromSession(sessionId);
        if (model == null)
        {
            _logger.LogTrace("Field Controller : SoilNutrientValueType() action : Field data is not available in session");
            return Task.FromResult(RedirectToDashboard());
        }
        BindNMPTFarmIdAndNameForNavigation(model);

        return Task.FromResult<IActionResult>(View(model));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult SoilNutrientValueType(FieldViewModel model)
    {
        _logger.LogTrace("Field Controller : SoilNutrientValueType() post action called");
        if (model.SoilAnalyses.SoilNutrientValueType == null)
        {
            ModelState.AddModelError("SoilAnalyses.SoilNutrientValueType", Resource.MsgSelectAnOptionBeforeContinuing);
        }
        BindNMPTFarmIdAndNameForNavigation(model);

        if (!ModelState.IsValid)
        {
            return View(model);
        }
        if (model.IsCheckAnswer)
        {
            FieldViewModel? fieldViewModel = _fieldLogic.LoadFieldDataFromSession(model.SessionId);
            if (fieldViewModel != null && fieldViewModel.SoilAnalyses != null && fieldViewModel.SoilAnalyses.SoilNutrientValueType == model.SoilAnalyses.SoilNutrientValueType)
            {
                model.SoilAnalyses.IsSoilNutrientValueTypeChange = false;
                _fieldLogic.SetFieldDataToSession(model);
                return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
            }
            else
            {
                model.SoilAnalyses.IsSoilNutrientValueTypeChange = true;
                _fieldLogic.SetFieldDataToSession(model);
            }
        }
        model.SoilAnalyses = SoilAnalysisNutrientValuesLogic
      .BindSoilNutrientValueType(model.SoilAnalyses);
        _fieldLogic.SetFieldDataToSession(model);

        return RedirectToAction("SoilNutrientValue", new { sessionId = model.SessionId });
    }

    private void DecimalPointValidationForSoilNutrientValues(FieldViewModel model, string key, decimal value)
    {
        if (key.Equals(_potassiumKey) || key.Equals(_magnesiumKey))
        {
            if (model.FarmRB209CountryID == (int)NMP.Commons.Enums.RB209Country.Scotland
                            && (ModelState.ContainsKey(key) && Math.Round(value, 1) != value))
            {
                ModelState.AddModelError(key, string.Format(Resource.MsgEnterAnAmountBetweenXAndYWithOneDecimalPlaces, 0, 9999));
            }
            else if (model.FarmRB209CountryID != (int)NMP.Commons.Enums.RB209Country.Scotland && ModelState.ContainsKey(key) &&
                    value % 1 != 0)
            {
                ModelState.AddModelError(key, string.Format(Resource.MsgEnterAnAmountBetweenXAndYWithNoDecimalPlaces, 0, 9999));
            }
        }
        else if(key.Equals(_organicMatterPercentageKey)&& model.SoilAnalyses.OrganicMatterPercentage.HasValue)
        {
            if (model.FarmRB209CountryID == (int)NMP.Commons.Enums.RB209Country.Scotland
                            && (ModelState.ContainsKey(key) && Math.Round(model.SoilAnalyses.OrganicMatterPercentage.Value, 2) != model.SoilAnalyses.OrganicMatterPercentage.Value))
            {
                ModelState.AddModelError(key, string.Format(Resource.MsgEnterAnAmountBetweenXAndYWithTwoDecimalPlaces, 0, 100));
            }
            else if (model.FarmRB209CountryID != (int)NMP.Commons.Enums.RB209Country.Scotland && ModelState.ContainsKey(key) &&
                    model.SoilAnalyses.OrganicMatterPercentage.Value % 1 != 0)
            {
                ModelState.AddModelError(key, string.Format(Resource.MsgOrganicMatterPercentage));
            }
        }
    }


    [HttpGet]
    public async Task<IActionResult> SoilNutrientValue(Guid? sessionId)
    {
        _logger.LogTrace("Field Controller : SoilNutrientValue() action called");
        FieldViewModel? model = _fieldLogic.LoadFieldDataFromSession(sessionId);
        if (model == null)
        {
            _logger.LogTrace("Field Controller : SoilNutrientValue() action : Field data is not available in session");
            return RedirectToDashboard();
        }
        BindNMPTFarmIdAndNameForNavigation(model);

        if (model.FarmRB209CountryID.HasValue && model.FarmRB209CountryID == (int)NMP.Commons.Enums.RB209Country.Scotland)
        {
            await BindViewbegForSoilNutrientValueData(model);
        }
        return View(model);
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SoilNutrientValue(FieldViewModel model)
    {
        _logger.LogTrace("Field Controller : SoilNutrientValue() post action called");

        try
        {
            ValidateSoilNutrientValues(model);

            BindNMPTFarmIdAndNameForNavigation(model);
            if (!ModelState.IsValid)
            {
                if (IsScotland(model))
                {
                    await BindViewbegForSoilNutrientValueData(model);
                }
                return View(model);
            }

            ApplyMethodologies(model);

            if (HasAnyNutrientValue(model) && model.SoilAnalyses.SoilNutrientValueType.HasValue)
            {
                var valueType = (NMP.Commons.Enums.SoilNutrientValueType)
                    model.SoilAnalyses.SoilNutrientValueType.Value;

                switch (valueType)
                {
                    case NMP.Commons.Enums.SoilNutrientValueType.Miligram:
                        if (!await PopulateNutrientIndexesAsync(model))
                        {
                            return View(model);
                        }
                        break;

                    case NMP.Commons.Enums.SoilNutrientValueType.Index:
                    case NMP.Commons.Enums.SoilNutrientValueType.Status:
                        ClearNutrientValues(model);
                        break;
                }
            }

            _fieldLogic.SetFieldDataToSession(model);

            return model.IsCheckAnswer
                ? RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId })
                : RedirectToAction(_lastHarvestYearActionName, new { sessionId = model.SessionId });
        }
        catch (Exception ex)
        {
            _logger.LogTrace(
                ex,
                "Field Controller : Exception in SoilNutrientValue() post action : {Message}, {StackTrace}",
                ex.Message,
                ex.StackTrace);

            ViewBag.Error = ex.Message;
            return View(model);
        }
    }

    private async Task BindViewbegForSoilNutrientValueData(FieldViewModel model)
    {
        var (nutrients, _) = await _fieldLogic.FetchNutrientsAsync();

        var (statusList, _) = await _soilService
            .FetchSoilNutrientStatusList(model.SoilAnalyses.PhosphorusMethodologyID.Value);
        if (statusList != null)
        {

            SoilAnalysisNutrientValuesLogic soilAnalysisNutrientValuesLogic = new SoilAnalysisNutrientValuesLogic();
            ViewBag.PhosphorusSelectList = soilAnalysisNutrientValuesLogic.BindViewBagForScotlandNutrient(statusList, nutrients, Resource.lblPhosphate, 1);
            ViewBag.PotassiumSelectList = soilAnalysisNutrientValuesLogic.BindViewBagForScotlandNutrient(statusList, nutrients, Resource.lblPotash, 2);
            ViewBag.MagnesiumSelectList = soilAnalysisNutrientValuesLogic.BindViewBagForScotlandNutrient(statusList, nutrients, Resource.lblMagnesium, 3);
        }
    }
    private static void ApplyMethodologies(FieldViewModel model)
    {
        if (!IsScotland(model))
        {
            model.SoilAnalyses.PhosphorusMethodologyID =
                (int)NMP.Commons.Enums.PhosphorusMethodology.Olsens;
        }

        var methodologyId = IsScotland(model)
            ? model.SoilAnalyses.PhosphorusMethodologyID
            : (int?)null;

        model.SoilAnalyses.PotassiumMethodologyID =
            methodologyId ?? (int)PotassiumMethodology.None;

        model.SoilAnalyses.MagnesiumMethodologyID =
            methodologyId ?? (int)MagnesiumMethodology.None;
    }

    private static bool IsScotland(FieldViewModel model)
    {
        return model.FarmRB209CountryID ==
               (int)NMP.Commons.Enums.RB209Country.Scotland;
    }

    private static bool HasAnyNutrientValue(FieldViewModel model) =>
    model.SoilAnalyses.Phosphorus != null ||
    model.SoilAnalyses.Potassium != null ||
    model.SoilAnalyses.Magnesium != null;

    private async Task<bool> PopulateNutrientIndexesAsync(FieldViewModel model)
    {
        var (nutrients, error) = await _fieldLogic.FetchNutrientsAsync();

        if (error != null || nutrients.Count == 0)
        {
            ViewBag.Error = error?.Message;
            return false;
        }

        if (!await TryPopulateIndexAsync(Resource.lblPhosphate, model.SoilAnalyses.Phosphorus, (id, value) => SetNutrientValue(value, model, 1), model.SoilAnalyses.PhosphorusMethodologyID.Value, nutrients, model.FarmRB209CountryID.Value))
        {
            return false;
        }

        if (!await TryPopulateIndexAsync(Resource.lblMagnesium, model.SoilAnalyses.Magnesium, (id, value) => SetNutrientValue(value, model, 2), model.SoilAnalyses.MagnesiumMethodologyID.Value, nutrients, model.FarmRB209CountryID.Value))
        {
            return false;
        }

        if (!await TryPopulateIndexAsync(Resource.lblPotash, model.SoilAnalyses.Potassium, (_, value) => SetPotashValue(value, model), model.SoilAnalyses.PotassiumMethodologyID.Value, nutrients, model.FarmRB209CountryID.Value))
        {
            return false;
        }

        return true;
    }
    static void SetNutrientValue(string value, FieldViewModel model, int nutrientId)
    {
        if (model.SoilAnalyses.PhosphorusMethodologyID == (int)NMP.Commons.Enums.PhosphorusMethodology.Sac)
        {
            if (nutrientId == (int)NMP.Commons.Enums.Nutrients.Phosphate)
            {
                model.SoilAnalyses.PhosphorusStatus = value;
            }
            else
            {
                model.SoilAnalyses.MagnesiumStatus = value;
            }
        }
        else
        {
            if (nutrientId == (int)NMP.Commons.Enums.Nutrients.Phosphate)
            {
                model.SoilAnalyses.PhosphorusIndex = Convert.ToInt32(value);
            }
            else
            {
                model.SoilAnalyses.MagnesiumIndex = Convert.ToInt32(value);
            }

        }
    }

    static void SetPotashValue(string value, FieldViewModel model)
    {
        if (model.SoilAnalyses.PhosphorusMethodologyID == (int)NMP.Commons.Enums.PhosphorusMethodology.Sac)
        {
            model.SoilAnalyses.PotassiumStatus = value;
        }
        else
        {
            model.PotassiumIndexValue = value;
        }
    }
    private async Task<bool> TryPopulateIndexAsync(string nutrientName, decimal? nutrientValue, Action<int, dynamic> assignIndex, int methodologyId, List<NutrientResponseWrapper> nutrients, int countryId)
    {
        if (nutrientValue == null)
        {
            return true;
        }

        var nutrientId = nutrients.FirstOrDefault(n => n.nutrient.Equals(nutrientName))?.nutrientId ?? 0;

        (string indexValue, Error error) = await _soilService.FetchSoilNutrientIndex(nutrientId, nutrientValue, methodologyId, countryId);

        if (error != null)
        {
            ViewBag.Error = error.Message;
            return false;
        }

        if (!string.IsNullOrWhiteSpace(indexValue))
        {
            assignIndex(nutrientId, indexValue.Trim());
        }

        return true;
    }

    private static void ClearNutrientValues(FieldViewModel model)
    {

        if (model.SoilAnalyses.SoilNutrientValueType == (int)NMP.Commons.Enums.SoilNutrientValueType.Index)
        {
            model.SoilAnalyses.Phosphorus = null;
            model.SoilAnalyses.Magnesium = null;
            model.SoilAnalyses.Potassium = null;
            model.SoilAnalyses.MagnesiumStatus = null;
            model.SoilAnalyses.PhosphorusStatus = null;
            model.SoilAnalyses.PotassiumStatus = null;
        }
        else if (model.SoilAnalyses.SoilNutrientValueType == (int)NMP.Commons.Enums.SoilNutrientValueType.Status)
        {
            model.SoilAnalyses.Phosphorus = null;
            model.SoilAnalyses.Magnesium = null;
            model.SoilAnalyses.Potassium = null;
            model.SoilAnalyses.PhosphorusIndex = null;
            model.SoilAnalyses.PhosphorusIndex = null;
            model.SoilAnalyses.PhosphorusIndex = null;
        }
        else if (model.SoilAnalyses.SoilNutrientValueType == (int)NMP.Commons.Enums.SoilNutrientValueType.Miligram)
        {
            model.SoilAnalyses.PhosphorusStatus = null;
            model.SoilAnalyses.PotassiumStatus = null;
            model.SoilAnalyses.MagnesiumStatus = null;

        }

    }
    private void ValidateSoilNutrientValuesData(FieldViewModel model)
    {
        ValidateSoilAnalysesPotassium();
        ValidateSoilAnalysesMagnesium();
        ValidateSoilAnalysesPhosphorus();

        if (model.SoilAnalyses != null && model.SoilAnalyses.Phosphorus != null)
        {
            if (model.FarmRB209CountryID == (int)NMP.Commons.Enums.RB209Country.Scotland
                   && (ModelState.ContainsKey(_soilAnalysesPhosphorusValue) && Math.Round(model.SoilAnalyses.Phosphorus.Value, 2) != model.SoilAnalyses.Phosphorus))
            {
                ModelState.AddModelError(_soilAnalysesPhosphorusValue, string.Format(Resource.MsgEnterAnAmountBetweenXAndYWithTwoDecimalPlaces, 0, 999));
            }
            else if (model.FarmRB209CountryID != (int)NMP.Commons.Enums.RB209Country.Scotland && ModelState.ContainsKey(_soilAnalysesPhosphorusValue) &&
        model.SoilAnalyses.Phosphorus.HasValue &&
        model.SoilAnalyses.Phosphorus.Value % 1 != 0)
            {
                ModelState.AddModelError(_soilAnalysesPhosphorusValue, string.Format(Resource.MsgEnterAnAmountBetweenXAndYWithNoDecimalPlaces, 0, 999));
            }
        }
        if (ModelState.IsValid && model.SoilAnalyses.PH == null && model.SoilAnalyses.Potassium == null &&
            model.SoilAnalyses.Phosphorus == null && model.SoilAnalyses.Magnesium == null)
        {
            ViewData["IsPostRequest"] = true;
            ModelState.AddModelError("FocusFirstEmptyField", Resource.MsgForPhPhosphorusPotassiumMagnesium);
        }
        ValidatePotassiumMagnesiumAndOrgMatter(model);
    }

    private void ValidatePotassiumMagnesiumAndOrgMatter(FieldViewModel model)
    {
        if (model.SoilAnalyses != null)
        {
            if (model.SoilAnalyses.Potassium.HasValue)
            {
                DecimalPointValidationForSoilNutrientValues(model, _soilAnalysesPotassiumValue, model.SoilAnalyses.Potassium.Value);
            }
            if (model.SoilAnalyses.Magnesium.HasValue)
            {
                DecimalPointValidationForSoilNutrientValues(model, _soilAnalysesMagnesiumValue, model.SoilAnalyses.Magnesium.Value);
            }
            if (model.SoilAnalyses.OrganicMatterPercentage.HasValue)
            {
                DecimalPointValidationForSoilNutrientValues(model, _organicMatterPercentageKey, model.SoilAnalyses.OrganicMatterPercentage.Value);
            }
        }
    }

    private void ValidateSoilNutrientIndex(FieldViewModel model)
    {
        ValidatePotassiumIndex(model);

        if (model.SoilAnalyses.PH == null && (string.IsNullOrWhiteSpace(model.PotassiumIndexValue)) &&
        model.SoilAnalyses.PhosphorusIndex == null && model.SoilAnalyses.MagnesiumIndex == null && model.SoilAnalyses.OrganicMatterPercentage == null)
        {
            ViewData["IsPostRequest"] = true;
            ModelState.AddModelError("FocusFirstEmptyField", Resource.MsgForPhPhosphorusPotassiumMagnesium);
        }

        ValidateSoilAnalysisPhosphorusIndex(model);
        ValidateSoilAnalysesMagnesiumIndex(model);
    }

    private void ValidateSoilNutrientValues(FieldViewModel model)
    {
        if (model.SoilAnalyses.SoilNutrientValueType.HasValue)
        {
            if (model.SoilAnalyses.SoilNutrientValueType.Value == (int)NMP.Commons.Enums.SoilNutrientValueType.Index)
            {
                ValidateSoilNutrientIndex(model);
            }
            else if (model.SoilAnalyses.SoilNutrientValueType.Value == (int)NMP.Commons.Enums.SoilNutrientValueType.Miligram)
            {
                ValidateSoilNutrientValuesData(model);
            }
            else if (model.FarmRB209CountryID.HasValue && model.FarmRB209CountryID.Value == (int)NMP.Commons.Enums.RB209Country.Scotland && (model.SoilAnalyses.SoilNutrientValueType.Value == (int)NMP.Commons.Enums.SoilNutrientValueType.Status || model.SoilAnalyses.SoilNutrientValueType.Value == (int)NMP.Commons.Enums.SoilNutrientValueType.Index))
            {
                ValidateSoilNutrientStatus(model);
            }
        }
        ValidateOrganicMatterPercentage(model);
    }

    private void ValidateOrganicMatterPercentage(FieldViewModel model)
    {
        if (model.SoilAnalyses.OrganicMatterPercentage != null)
        {
            var value = model.SoilAnalyses.OrganicMatterPercentage.Value;

            if (value < 0 || value > 100)
            {
                ModelState.AddModelError(_organicMatterPercentageKey, string.Format(Resource.MsgEnterAnAmountBetweenXAndYWithNoDecimalPlaces, 0, 100));
            }
        }
        if ((!ModelState.IsValid) && ModelState.ContainsKey(_organicMatterPercentageKey))
        {
            var error = ModelState[_organicMatterPercentageKey]?.Errors.Count > 0 ?
                            ModelState[_organicMatterPercentageKey]?.Errors[0].ErrorMessage.ToString() : null;

            if (error != null && error.Equals(string.Format(Resource.lblEnterNumericValue, ModelState[_organicMatterPercentageKey].AttemptedValue, Resource.lblOrganicMatterPercentageForError)))
            {
                ModelState[_organicMatterPercentageKey]?.Errors.Clear();
                ModelState[_organicMatterPercentageKey]?.Errors.Add(Resource.MsgOrganicMatterPercentage);

            }
        }
    }

    private void ValidateSoilNutrientStatus(FieldViewModel model)
    {
        if (ModelState.IsValid && model.SoilAnalyses.PH == null && model.SoilAnalyses.PotassiumStatus == null &&
                    model.SoilAnalyses.PhosphorusStatus == null && model.SoilAnalyses.MagnesiumStatus == null)
        {
            ViewData["IsPostRequest"] = true;
            ModelState.AddModelError("FocusFirstEmptyField", Resource.MsgForPhPhosphorusPotassiumMagnesium);
        }
    }
    private void ValidateSoilAnalysesMagnesium()
    {
        if ((!ModelState.IsValid) && ModelState.ContainsKey(_soilAnalysesMagnesiumValue))
        {
            var InvalidFormatError = ModelState[_soilAnalysesMagnesiumValue]?.Errors.Count > 0 ?
                            ModelState[_soilAnalysesMagnesiumValue]?.Errors[0].ErrorMessage.ToString() : null;

            if (InvalidFormatError != null && InvalidFormatError.Equals(string.Format(Resource.lblEnterNumericValue, ModelState[_soilAnalysesMagnesiumValue].AttemptedValue, Resource.lblMagnesiumPerLitreOfSoil)))
            {
                ModelState[_soilAnalysesMagnesiumValue]?.Errors.Clear();
                ModelState[_soilAnalysesMagnesiumValue]?.Errors.Add(Resource.MsgEnterValidValueForNutrient);

            }
        }
    }

    private void ValidateSoilAnalysesPhosphorus()
    {
        if ((!ModelState.IsValid) && ModelState.ContainsKey(_soilAnalysesPhosphorusValue))
        {
            var InvalidFormatError = ModelState[_soilAnalysesPhosphorusValue]?.Errors.Count > 0 ?
                            ModelState[_soilAnalysesPhosphorusValue]?.Errors[0].ErrorMessage.ToString() : null;

            if (InvalidFormatError != null && InvalidFormatError.Equals(string.Format(Resource.lblEnterNumericValue, ModelState[_soilAnalysesPhosphorusValue].AttemptedValue, Resource.lblPhosphorusPerLitreOfSoil)))
            {
                ModelState[_soilAnalysesPhosphorusValue]?.Errors.Clear();
                ModelState[_soilAnalysesPhosphorusValue]?.Errors.Add(Resource.MsgEnterValidValueForPhosphorus);
            }
        }
    }

    private void ValidateSoilAnalysesPotassium()
    {
        if ((!ModelState.IsValid) && ModelState.ContainsKey(_soilAnalysesPotassiumValue))
        {
            var InvalidFormatError = ModelState[_soilAnalysesPotassiumValue]?.Errors.Count > 0 ?
                            ModelState[_soilAnalysesPotassiumValue]?.Errors[0].ErrorMessage.ToString() : null;

            if (InvalidFormatError != null && InvalidFormatError.Equals(string.Format(Resource.lblEnterNumericValue, ModelState[_soilAnalysesPotassiumValue].AttemptedValue, Resource.lblPotassiumPerLitreOfSoil)))
            {
                ModelState[_soilAnalysesPotassiumValue]?.Errors.Clear();
                ModelState[_soilAnalysesPotassiumValue]?.Errors.Add(Resource.MsgEnterValidValueForNutrient);
            }
        }
    }

    private void ValidateSoilAnalysesMagnesiumIndex(FieldViewModel model)
    {

        int magnesiumIndexIndexMaxValue = 9;
        if (model.SoilAnalyses.MagnesiumIndex.HasValue && (model.SoilAnalyses.MagnesiumIndex > magnesiumIndexIndexMaxValue || model.SoilAnalyses.PhosphorusIndex < 0))
        {
            ModelState.AddModelError(_magnesiumIndexValue, string.Format(Resource.MsgEnterValidValueForNutrientIndex, magnesiumIndexIndexMaxValue));
        }
        if ((!ModelState.IsValid) && ModelState.ContainsKey(_magnesiumIndexValue))
        {
            var InvalidFormatError = ModelState[_magnesiumIndexValue]?.Errors.Count > 0 ?
                            ModelState[_magnesiumIndexValue]?.Errors[0].ErrorMessage.ToString() : null;

            if (InvalidFormatError != null && InvalidFormatError.Equals(string.Format(Resource.lblEnterNumericValue, ModelState[_magnesiumIndexValue].AttemptedValue, Resource.lblMagnesiumIndex)))
            {
                ModelState[_magnesiumIndexValue]?.Errors.Clear();
                ModelState[_magnesiumIndexValue]?.Errors.Add(string.Format(Resource.MsgForNotValidValueForNutrient, Resource.lblMagnesiumMg, 0, 9));
            }
        }
    }

    private void ValidateSoilAnalysisPhosphorusIndex(FieldViewModel model)
    {

        int phosphorusIndexMaxValue = 9;
        if (model.SoilAnalyses.PhosphorusIndex.HasValue && (model.SoilAnalyses.PhosphorusIndex > phosphorusIndexMaxValue || model.SoilAnalyses.PhosphorusIndex < 0))
        {
            ModelState.AddModelError(_phosphorusIndexValue, string.Format(Resource.MsgEnterValidValueForNutrientIndex, phosphorusIndexMaxValue));
        }
        if ((!ModelState.IsValid) && ModelState.ContainsKey(_phosphorusIndexValue))
        {
            var InvalidFormatError = ModelState[_phosphorusIndexValue]?.Errors.Count > 0 ?
                            ModelState[_phosphorusIndexValue]?.Errors[0].ErrorMessage.ToString() : null;

            if (InvalidFormatError != null && InvalidFormatError.Equals(string.Format(Resource.lblEnterNumericValue, ModelState[_phosphorusIndexValue].AttemptedValue, Resource.lblPhosphorusIndex)))
            {
                ModelState[_phosphorusIndexValue]?.Errors.Clear();
                ModelState[_phosphorusIndexValue]?.Errors.Add(string.Format(Resource.MsgForNotValidValueForNutrient, Resource.lblPhosphorusP, 0, 9));
            }
        }
    }

    private void ValidatePotassiumIndex(FieldViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.PotassiumIndexValue))
            return;

        int maxValue = 9;

        var value = model.PotassiumIndexValue.Replace(" ", "");

        if (int.TryParse(value, out int numericValue))
        {
            if (numericValue < 0 || numericValue > maxValue)
            {
                ModelState.AddModelError(
                    _potassiumIndexValue,
                    string.Format(Resource.MsgEnterValidValueForNutrientIndex, maxValue));
                return;
            }

            if (numericValue == 2)
            {
                ModelState.AddModelError(
                    _potassiumIndexValue,
                    string.Format(Resource.MsgValueIsNotAValidValueForPotassium, numericValue));
            }

            return;
        }

        if (value != Resource.lblTwoMinus && value != Resource.lblTwoPlus)
        {
            ModelState.AddModelError(
                _potassiumIndexValue,
                Resource.MsgValidationForPotasium);
        }
    }

    [HttpGet]
    public async Task<IActionResult> CropGroups(Guid sessionId)
    {
        _logger.LogTrace("Field Controller : CropGroups() action called");
        FieldViewModel? model = _fieldLogic.LoadFieldDataFromSession(sessionId);

        if (model == null)
        {
            _logger.LogTrace("Field Controller : CropGroups() action : Field data is not available in session");
            return RedirectToDashboard();
        }

        BindNMPTFarmIdAndNameForNavigation(model);
        try
        {
            List<CropGroupResponse> cropGroupList = await _fieldLogic.FetchArableCropGroups();
            ViewBag.CropGroupList = model.FarmRB209CountryID == (int)NMP.Commons.Enums.RB209Country.Scotland ? cropGroupList : cropGroupList.Where(x => x.CropGroupId != (int)NMP.Commons.Enums.CropGroup.Grass && model.FarmRB209CountryID == (int)NMP.Commons.Enums.RB209Country.England);
            return View(model);
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Field Controller : Exception in CropGroups() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);

            if (model.RecentSoilAnalysisQuestion.HasValue && model.RecentSoilAnalysisQuestion.Value)
            {
                ViewBag.Error = ex.Message;
                return RedirectToAction("SoilNutrientValue", new { sessionId = model.SessionId });
            }
            else if (model.PreviousCroppings.HasGrassInLastThreeYear != null)
            {
                TempData[_errorTempData] = ex.Message;
                return RedirectToAction("HasGrassInLastThreeYear", new { sessionId = model.SessionId });
            }
            else
            {
                TempData[_errorTempData] = ex.Message;
                return RedirectToAction(_recentSoilAnalysisQuestion, new { sessionId = model.SessionId });
            }
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CropGroups(FieldViewModel field)
    {
        _logger.LogTrace("Field Controller : CropGroups() post action called");
        if (field.CropGroupId == null)
        {
            ModelState.AddModelError("CropGroupId", string.Format(Resource.MsgSelectANameOfFieldBeforeContinuing, Resource.lblCropGroup.ToLower()));
        }
        BindNMPTFarmIdAndNameForNavigation(field);
        if (!ModelState.IsValid)
        {

            List<CropGroupResponse> cropGroupList = await _fieldLogic.FetchArableCropGroups();
            ViewBag.CropGroupList = field.FarmRB209CountryID == (int)NMP.Commons.Enums.RB209Country.Scotland ? cropGroupList : cropGroupList.Where(x => x.CropGroupId != (int)NMP.Commons.Enums.CropGroup.Grass && field.FarmRB209CountryID == (int)NMP.Commons.Enums.RB209Country.England);
            return View(field);
        }

        FieldViewModel? fieldData = _fieldLogic.LoadFieldDataFromSession(field.SessionId);

        if (fieldData == null)
        {
            _logger.LogTrace("Field Controller : CropGroups() post action : Field data is not available in session");
            return RedirectToDashboard();
        }

        if (fieldData.CropGroupId != field.CropGroupId)
        {
            field.CropType = string.Empty;
            field.CropTypeID = null;
        }

        field.CropGroup = await _fieldLogic.FetchCropGroupById(field.CropGroupId.Value);
        _fieldLogic.SetFieldDataToSession(field);

        return RedirectToAction(_cropTypesActionName, new { sessionId = field.SessionId });
    }

    [HttpGet]
    public async Task<IActionResult> CropTypes(Guid? sessionId)
    {
        _logger.LogTrace($"Field Controller : CropTypes() action called");
        FieldViewModel? model = _fieldLogic.LoadFieldDataFromSession(sessionId);

        try
        {
            if (model == null)
            {
                _logger.LogTrace("Field Controller : CropTypes() action : Field data is not available in session");
                return RedirectToDashboard();
            }

            BindNMPTFarmIdAndNameForNavigation(model);
            List<CropTypeResponse> cropTypeList = await _fieldLogic.FetchCropTypes(model.CropGroupId ?? 0, model.FarmRB209CountryID);
            ViewBag.CropTypeList = cropTypeList;
            if (cropTypeList.Count == 1)
            {
                model.CropTypeID = cropTypeList[0].CropTypeId;
                model.CropType = cropTypeList[0].CropType;
                _fieldLogic.SetFieldDataToSession(model);
                if (!string.IsNullOrWhiteSpace(model.EncryptedIsUpdate))
                {
                    return RedirectToAction(_updateFieldActionName, new { sessionId = model.SessionId });
                }
                return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });

            }
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Field Controller : Exception in CropTypes() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData[_errorTempData] = ex.Message;
            return RedirectToAction(_cropGroupsActionName, new { sessionId = sessionId });
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CropTypes(FieldViewModel field)
    {
        _logger.LogTrace("Field Controller : CropTypes() post action called");
        if (field.CropTypeID == null)
        {
            ModelState.AddModelError("CropTypeID", string.Format(Resource.MsgSelectANameOfFieldBeforeContinuing, Resource.lblCropType.ToLower()));
        }
        BindNMPTFarmIdAndNameForNavigation(field);
        if (!ModelState.IsValid)
        {
            List<CropTypeResponse> cropTypes = await _fieldLogic.FetchCropTypes(field.CropGroupId ?? 0, field.FarmRB209CountryID);
            ViewBag.CropTypeList = cropTypes;
            return View(field);
        }
        field.CropType = await _fieldLogic.FetchCropTypeById(field.CropTypeID.Value);
        _fieldLogic.SetFieldDataToSession(field);
        if (field.IsCheckAnswer)
        {
            if (field.CropTypeID == (int)NMP.Commons.Enums.CropTypes.FodderBeet && field.FarmRB209CountryID == (int)NMP.Commons.Enums.FarmCountry.Scotland)
            {
                return RedirectToAction("CropInfoOne", new { sessionId = field.SessionId });
            }
            return RedirectToAction(_checkAnswerActionName, new { sessionId = field.SessionId });
        }
        if (!string.IsNullOrWhiteSpace(field.EncryptedIsUpdate))
        {
            return RedirectToAction(_updateFieldActionName, new { sessionId = field.SessionId });
        }
        if (field.CropTypeID == (int)NMP.Commons.Enums.CropTypes.FodderBeet && field.FarmRB209CountryID == (int)NMP.Commons.Enums.FarmCountry.Scotland)
        {
            return RedirectToAction("CropInfoOne", new { sessionId = field.SessionId });
        }
        return RedirectToAction(_checkAnswerActionName, new { sessionId = field.SessionId });
    }

    [HttpGet]
    public async Task<IActionResult> CropInfoOne(Guid? sessionId)
    {
        _logger.LogTrace($"Field Controller : CropTypes() action called");
        FieldViewModel? model = _fieldLogic.LoadFieldDataFromSession(sessionId);

        try
        {
            if (model == null)
            {
                _logger.LogError("Field Controller : Session not found in CropInfoOne() action");
                return RedirectToDashboard();
            }
            BindNMPTFarmIdAndNameForNavigation(model);
            await BindCropInfoViewBag(model);

        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Field Controller : Exception in CropTypes() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData[_errorTempData] = ex.Message;
            return RedirectToAction(_cropGroupsActionName, new { sessionId = sessionId });
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CropInfoOne(FieldViewModel model)
    {
        _logger.LogTrace("Field Controller : CropInfoOne() post action called");

        try
        {
            if (model.CropInfo1 == null)
            {
                ModelState.AddModelError("CropInfo1", Resource.MsgSelectAnOptionBeforeContinuing);
            }
            BindNMPTFarmIdAndNameForNavigation(model);

            if (!ModelState.IsValid)
            {
                await BindCropInfoViewBag(model);
                return View(model);
            }

            _fieldLogic.SetFieldDataToSession(model);
            if (model.IsCheckAnswer)
            {
                return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
            }
            if (!string.IsNullOrWhiteSpace(model.EncryptedIsUpdate))
            {
                return RedirectToAction(_updateFieldActionName, new { sessionId = model.SessionId });
            }
            return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Field Controller : Exception in CropInfoOne() post action : {Message}, {StackTrace}",
                ex.Message, ex.StackTrace);
            TempData["CropInfoOneError"] = ex.Message;
            return RedirectToAction("CropInfo1", new { sessionId = model.SessionId });
        }

    }

    public async Task<IActionResult> BackCheckAnswer(Guid sessionId)
    {
        _logger.LogTrace("Field Controller : BackCheckAnswer() action called");
        FieldViewModel? model = _fieldLogic.LoadFieldDataFromSession(sessionId);

        if (model == null)
        {
            _logger.LogTrace("Field Controller : BackCheckAnswer() action : Field data is not available in session");
            return RedirectToDashboard();
        }

        model.IsCheckAnswer = false;
        _fieldLogic.SetFieldDataToSession(model);
        List<CropTypeResponse> cropTypeList = await _fieldLogic.FetchCropTypes(model.CropGroupId ?? 0, model.FarmRB209CountryID);
        if (model.PreviousCroppings.HasGrassInLastThreeYear != null && model.PreviousCroppings.HasGrassInLastThreeYear.Value)
        {
            return await BackActionCheckAnswerForPreviousCropping(model, cropTypeList);
        }
        if (model.CropTypeID == (int)NMP.Commons.Enums.CropTypes.FodderBeet && model.FarmRB209CountryID == (int)NMP.Commons.Enums.FarmCountry.Scotland)
        {
            return RedirectToAction("CropInfoOne", new { sessionId = model.SessionId });
        }
        
        if (cropTypeList.Count == 1)
        {
            return await Task.FromResult(RedirectToAction(_cropGroupsActionName, new { sessionId = model.SessionId }));
        }
        return await Task.FromResult(RedirectToAction(_cropTypesActionName, new { sessionId = model.SessionId }));
    }

    private async Task<IActionResult> BackActionCheckAnswerForPreviousCropping(FieldViewModel model, List<CropTypeResponse> cropTypeList)
    {
        if (!model.PreviousGrassYears.Contains(model.LastHarvestYear ?? 0))
        {
            if (cropTypeList.Count == 1)
            {
                return await Task.FromResult(RedirectToAction(_cropGroupsActionName, new { sessionId = model.SessionId }));
            }
            return await Task.FromResult(RedirectToAction(_cropTypesActionName, new { sessionId = model.SessionId }));
        }
        else
        {
            if (model.PreviousCroppings.HasGreaterThan30PercentClover == false)
            {
                return await Task.FromResult(RedirectToAction("SoilNitrogenSupplyItems", new { sessionId = model.SessionId }));
            }
            else
            {
                return await Task.FromResult(RedirectToAction("HasGreaterThan30PercentClover", new { sessionId = model.SessionId }));
            }
        }
    }

    [HttpGet]
    public async Task<IActionResult> CheckAnswer(Guid sessionId)
    {
        _logger.LogTrace("Field Controller : CheckAnswer() action called");
        FieldViewModel? model = _fieldLogic.LoadFieldDataFromSession(sessionId);
        try
        {
            if (model == null)
            {
                _logger.LogTrace("Field Controller : CheckAnswer() Field Data session not found");
                return RedirectToDashboard();
            }
            BindNMPTFarmIdAndNameForNavigation(model);
            model.IsGrassLastThreeHarvestYearChange = false;
            ViewBag.IsAdding = true;
            model.IsRecentSoilAnalysisQuestionChange = false;
            model.IsCheckAnswer = true;
            model.IsLastHarvestYearChange = false;
            model.SoilAnalyses.IsSoilAnalysesMethodChange = false;
            model.SoilAnalyses.IsSoilNutrientValueTypeChange = false;
            if (model.SoilOverChalk != null && model.SoilTypeID != (int)NMP.Commons.Enums.SoilTypeEngland.Shallow)
            {
                model.SoilOverChalk = null;
            }
            if (model.SoilReleasingClay != null && model.SoilTypeID != (int)NMP.Commons.Enums.SoilTypeEngland.DeepClayey)
            {
                model.SoilReleasingClay = null;
                model.IsSoilReleasingClay = false;
            }
            await BindCropInfoViewBag(model);
            List<CommonResponse> grassManagements = await _fieldLogic.GetGrassManagementOptions();
            ViewBag.GrassManagementOption = grassManagements?.FirstOrDefault(x => x.Id == model.PreviousCroppings.GrassManagementOptionID)?.Name;

            List<CommonResponse> soilNitrogenSupplyItems = await _fieldLogic.GetSoilNitrogenSupplyItems();
            ViewBag.SoilNitrogenSupplyItem = soilNitrogenSupplyItems?.FirstOrDefault(x => x.Id == model.PreviousCroppings.SoilNitrogenSupplyItemID)?.Name;
            model.IsHasGrassInLastThreeYearChange = false;
            await FetchSelectedNVZName(model);
            await FetchMethodologyName(model);
            await FetchPscIndexName(model);
            ViewBag.farmNvzListCount = await BindNitrateVulnerableZones(model);
            _fieldLogic.SetFieldDataToSession(model);

        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Field Controller : Exception in CheckAnswer() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData[_errorTempData] = ex.Message;
            return RedirectToAction(_cropTypesActionName, new { sessionId = sessionId });
        }
        return View(model);

    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckAnswer(FieldViewModel model)
    {
        _logger.LogTrace("Field Controller : CheckAnswer() post action called");
        try
        {
            ValidateCheckAnwser(model, true);
            ViewBag.IsAdding = true;
            BindNMPTFarmIdAndNameForNavigation(model);
            if (!ModelState.IsValid)
            {
                return await GetDataForInvalidModelState(model);
            }

            int userId = Convert.ToInt32(HttpContext.User.FindFirst("UserId")?.Value);
            var farmId = _farmDataProtector.Unprotect(model.EncryptedFarmId);
            ResetPkBalance(model);

            if (model.FarmRB209CountryID != (int)NMP.Commons.Enums.RB209Country.Scotland)
            {
                model.NVZProgrammeID = (model.IsWithinNVZ.HasValue && model.IsWithinNVZ.Value) ? (int)NMP.Commons.Enums.NvzProgram.CurrentNVZRule : (int)NMP.Commons.Enums.NvzProgram.NotInNVZ;
            }

            Error? error = new Error();
            (FarmResponse? farm, error) = await _farmLogic.FetchFarmByIdAsync(Convert.ToInt32(farmId));
            List<PreviousCroppingData> previousCropping = BindPreviousCroppingList(model);

            BindPotassium(model);

            SoilAnalysis? soilAnalysis = null;
            soilAnalysis = BindSoilAnalysisData(model, userId, soilAnalysis);
            FieldData fieldData = FieldDataForSave(model, userId, previousCropping, soilAnalysis);

            (Field? fieldResponse, Error? error1) = await _fieldLogic.AddFieldAsync(fieldData, farm.ID??0, farm.Name);
            if (error1 == null && fieldResponse != null)
            {
                string success = _farmDataProtector.Protect("true");
                string fieldName = _farmDataProtector.Protect(fieldResponse.Name);
                _fieldLogic.RemoveFieldDataFromSession(model.SessionId);

                return RedirectToAction(_manageFarmFieldsActionName, new { id = model.EncryptedFarmId, q = success, name = fieldName });
            }
            else
            {
                TempData[_addFieldErrorTempData] = Resource.MsgWeCouldNotAddYourFieldPleaseTryAgainLater;
                return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
            }
        }
        catch (Exception ex)
        {
            TempData[_addFieldErrorTempData] = ex.Message;
            return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
        }


    }

    private static List<PreviousCroppingData> BindPreviousCroppingList(FieldViewModel model)
    {
        List<PreviousCroppingData> previousCropping = new List<PreviousCroppingData>();
        if (model.FarmRB209CountryID != (int)NMP.Commons.Enums.RB209Country.Scotland)
        {
            if (model.IsPreviousYearGrass == true && model.PreviousGrassYears != null)
            {
                BindPreviousCroppingData(model, previousCropping);
            }
            else
            {
                BindPrevCroppingDataForSave(model, previousCropping);
            }
        }
        else
        {
            var newPreviousCropping = new PreviousCroppingData
            {
                CropGroupID = model.CropGroupId,
                CropTypeID = model.CropTypeID,
                HasGrassInLastThreeYear = false,
                HarvestYear = model.LastHarvestYear,
                LayDuration = null,
                GrassManagementOptionID = null,
                HasGreaterThan30PercentClover = null,
                SoilNitrogenSupplyItemID = null,
                CropInfo1 = model.CropInfo1,
                PreviousGrassID = null
            };
            previousCropping.Add(newPreviousCropping);
        }

        return previousCropping;
    }

    private static void ResetPkBalance(FieldViewModel model)
    {
        if (model.SoilAnalyses.Date != null && model.SoilAnalyses.Potassium != null || model.SoilAnalyses.Phosphorus != null || (!string.IsNullOrWhiteSpace(model.PotassiumIndexValue)) || model.SoilAnalyses.PhosphorusIndex != null)
        {
            model.PKBalance.PBalance = 0;
            model.PKBalance.KBalance = 0;
            model.PKBalance.Year = model.SoilAnalyses.Date.Value.Year;
        }
        else
        {
            model.PKBalance = null;
        }
    }

    static FieldData FieldDataForSave(FieldViewModel model, int userId, List<PreviousCroppingData> previousCropping, SoilAnalysis? soilAnalysis)
    {
        FieldData fieldData = new FieldData
        {
            Field = new Field
            {
                //ID= model.ID,
                SoilTypeID = model.SoilTypeID,
                NVZProgrammeID = model.NVZProgrammeID,
                Name = model.Name,
                LPIDNumber = model.LPIDNumber,
                NationalGridReference = model.NationalGridReference,
                OtherReference = model.OtherReference,
                TotalArea = model.TotalArea,
                CroppedArea = model.CroppedArea,
                ManureNonSpreadingArea = model.ManureNonSpreadingArea,
                SoilReleasingClay = model.SoilReleasingClay,
                SoilOverChalk = model.SoilOverChalk,
                IsWithinNVZ = model.IsWithinNVZ,
                IsAbove300SeaLevel = model.IsAbove300SeaLevel,
                IsActive = true,
                PscIndexID = model.PscIndexID,
                CreatedOn = DateTime.Now,
                CreatedByID = userId,
                ModifiedOn = model.ModifiedOn,
                ModifiedByID = model.ModifiedByID
            },
            SoilAnalysis = soilAnalysis,
            PKBalance = model.PKBalance != null ? model.PKBalance : null,
            PreviousCroppings = previousCropping
        };
        return fieldData;
    }
    static SoilAnalysis? BindSoilAnalysisData(FieldViewModel model, int userId, SoilAnalysis? soilAnalysis)
    {
        if (model.RecentSoilAnalysisQuestion.HasValue && model.RecentSoilAnalysisQuestion.Value)
        {
            soilAnalysis = new SoilAnalysis()
            {
                Year = model.SoilAnalyses.Date.Value.Month >= 8 ? model.SoilAnalyses.Date.Value.Year + 1 : model.SoilAnalyses.Date.Value.Year,
                SulphurDeficient = model.SoilAnalyses.SulphurDeficient,
                Date = model.SoilAnalyses.Date,
                PH = model.SoilAnalyses.PH,
                PhosphorusMethodologyID = model.SoilAnalyses.PhosphorusMethodologyID,
                Phosphorus = model.SoilAnalyses.Phosphorus,
                PhosphorusIndex = model.SoilAnalyses.PhosphorusIndex,
                Potassium = model.SoilAnalyses.Potassium,
                PotassiumIndex = model.SoilAnalyses.PotassiumIndex,
                Magnesium = model.SoilAnalyses.Magnesium,
                MagnesiumIndex = model.SoilAnalyses.MagnesiumIndex,
                SoilNitrogenSupply = model.SoilAnalyses.SoilNitrogenSupply,
                SoilNitrogenSupplyIndex = model.SoilAnalyses.SoilNitrogenSupplyIndex,
                SoilNitrogenSampleDate = model.SampleForSoilMineralNitrogen,
                Sodium = model.SoilAnalyses.Sodium,
                Lime = model.SoilAnalyses.Lime,
                PhosphorusStatus = model.SoilAnalyses.PhosphorusStatus,
                PotassiumMethodologyID = model.SoilAnalyses.PotassiumMethodologyID,
                PotassiumStatus = model.SoilAnalyses.PotassiumStatus,
                MagnesiumMethodologyID = model.SoilAnalyses.MagnesiumMethodologyID,
                MagnesiumStatus = model.SoilAnalyses.MagnesiumStatus,
                NitrogenResidueGroup = model.SoilAnalyses.NitrogenResidueGroup,
                OrganicMatterPercentage = model.SoilAnalyses.OrganicMatterPercentage,
                Comments = model.SoilAnalyses.Comments,
                PreviousID = model.SoilAnalyses.PreviousID,
                CreatedOn = DateTime.Now,
                CreatedByID = userId,
                ModifiedOn = model.SoilAnalyses.ModifiedOn,
                ModifiedByID = model.SoilAnalyses.ModifiedByID
            };
        }

        return soilAnalysis;
    }
    static void BindPotassium(FieldViewModel model)
    {
        if (!string.IsNullOrWhiteSpace(model.PotassiumIndexValue))
        {
            model.PotassiumIndexValue = model.PotassiumIndexValue.Replace(" ", "");
            if (model.PotassiumIndexValue == Resource.lblTwoMinus)
            {
                model.SoilAnalyses.PotassiumIndex = Convert.ToInt32(Resource.lblMinusTwo);
            }
            else if (model.PotassiumIndexValue == Resource.lblTwoPlus)
            {
                model.SoilAnalyses.PotassiumIndex = Convert.ToInt32(Resource.lblPlusTwo);
            }
            else
            {
                model.SoilAnalyses.PotassiumIndex = Convert.ToInt32(model.PotassiumIndexValue.Trim());
            }
        }
    }

    static void BindPrevCroppingDataForSave(FieldViewModel model, List<PreviousCroppingData> previousCropping)
    {
        var newPreviousCropping = new PreviousCroppingData
        {
            CropGroupID = model.CropGroupId,
            CropTypeID = model.CropTypeID,
            HasGrassInLastThreeYear = model.PreviousCroppings.HasGrassInLastThreeYear ?? false,
            HarvestYear = model.LastHarvestYear,
            LayDuration = null,
            GrassManagementOptionID = null,
            HasGreaterThan30PercentClover = null,
            SoilNitrogenSupplyItemID = null,
            CropInfo1 = model.CropInfo1
        };
        previousCropping.Add(newPreviousCropping);

        if (model.PreviousGrassYears != null)
        {
            model.CropGroupId = (int)CropGroup.Grass;
            model.CropTypeID = (int)NMP.Commons.Enums.CropTypes.Grass;
            foreach (var year in model.PreviousGrassYears)
            {
                model.PreviousCroppings.HarvestYear = year;

                var newPreviousGass = new PreviousCroppingData
                {
                    CropGroupID = model.CropGroupId,
                    CropTypeID = model.CropTypeID,
                    HasGrassInLastThreeYear = model.PreviousCroppings.HasGrassInLastThreeYear ?? false,
                    HarvestYear = year,
                    LayDuration = model.PreviousCroppings.LayDuration,
                    GrassManagementOptionID = model.PreviousCroppings.GrassManagementOptionID,
                    HasGreaterThan30PercentClover = model.PreviousCroppings.HasGreaterThan30PercentClover,
                    SoilNitrogenSupplyItemID = model.PreviousCroppings.SoilNitrogenSupplyItemID
                };
                previousCropping.Add(newPreviousGass);
            }
            if (model.PreviousGrassYears.Count < 3)
            {
                if (!model.PreviousGrassYears.Any(x => x == model.LastHarvestYear - 1))
                {
                    newPreviousCropping = new PreviousCroppingData
                    {
                        CropGroupID = (int)CropGroup.Other,
                        CropTypeID = (int)NMP.Commons.Enums.CropTypes.Other,
                        HarvestYear = model.LastHarvestYear - 1,
                        HasGrassInLastThreeYear = true
                    };
                    previousCropping.Add(newPreviousCropping);
                }
                if (!model.PreviousGrassYears.Any(x => x == model.LastHarvestYear - 2))
                {
                    newPreviousCropping = new PreviousCroppingData
                    {
                        CropGroupID = (int)CropGroup.Other,
                        CropTypeID = (int)NMP.Commons.Enums.CropTypes.Other,
                        HarvestYear = model.LastHarvestYear - 2,
                        HasGrassInLastThreeYear = true
                    };
                    previousCropping.Add(newPreviousCropping);
                }
            }
        }
        else
        {
            newPreviousCropping = new PreviousCroppingData
            {
                CropGroupID = (int)CropGroup.Other,
                CropTypeID = (int)NMP.Commons.Enums.CropTypes.Other,
                HarvestYear = model.LastHarvestYear - 1,
                HasGrassInLastThreeYear = model.PreviousCroppings.HasGrassInLastThreeYear ?? false,
            };
            previousCropping.Add(newPreviousCropping);

            newPreviousCropping = new PreviousCroppingData
            {
                CropGroupID = (int)CropGroup.Other,
                CropTypeID = (int)NMP.Commons.Enums.CropTypes.Other,
                HarvestYear = model.LastHarvestYear - 2,
                HasGrassInLastThreeYear = model.PreviousCroppings.HasGrassInLastThreeYear ?? false,
            };
            previousCropping.Add(newPreviousCropping);
        }
    }
    static void BindPreviousCroppingData(FieldViewModel model, List<PreviousCroppingData> previousCropping)
    {
        model.CropGroupId = (int)NMP.Commons.Enums.CropGroup.Grass;
        model.CropTypeID = (int)NMP.Commons.Enums.CropTypes.Grass;
        foreach (var year in model.PreviousGrassYears)
        {
            model.PreviousCroppings.HarvestYear = year;

            var newPreviousCropping = new PreviousCroppingData
            {
                CropGroupID = model.CropGroupId,
                CropTypeID = model.CropTypeID,
                HasGrassInLastThreeYear = model.PreviousCroppings.HasGrassInLastThreeYear ?? false,
                HarvestYear = year,
                LayDuration = model.PreviousCroppings.LayDuration,
                GrassManagementOptionID = model.PreviousCroppings.GrassManagementOptionID,
                HasGreaterThan30PercentClover = model.PreviousCroppings.HasGreaterThan30PercentClover,
                SoilNitrogenSupplyItemID = model.PreviousCroppings.SoilNitrogenSupplyItemID
            };
            previousCropping.Add(newPreviousCropping);
        }

        if (model.PreviousGrassYears.Count < 3)
        {
            if (!model.PreviousGrassYears.Any(x => x == model.LastHarvestYear - 1))
            {
                var newPreviousCropping = new PreviousCroppingData
                {
                    CropGroupID = (int)NMP.Commons.Enums.CropGroup.Other,
                    CropTypeID = (int)NMP.Commons.Enums.CropTypes.Other,
                    HarvestYear = model.LastHarvestYear - 1,
                    HasGrassInLastThreeYear = model.PreviousCroppings.HasGrassInLastThreeYear,
                };
                previousCropping.Add(newPreviousCropping);
            }
            if (!model.PreviousGrassYears.Any(x => x == model.LastHarvestYear - 2))
            {
                var newPreviousCropping = new PreviousCroppingData
                {
                    CropGroupID = (int)NMP.Commons.Enums.CropGroup.Other,
                    CropTypeID = (int)NMP.Commons.Enums.CropTypes.Other,
                    HarvestYear = model.LastHarvestYear - 2,
                    HasGrassInLastThreeYear = model.PreviousCroppings.HasGrassInLastThreeYear,
                };
                previousCropping.Add(newPreviousCropping);
            }
        }
    }
    async Task<IActionResult> GetDataForInvalidModelState(FieldViewModel model)
    {
        await FetchSelectedNVZName(model);
        await FetchMethodologyName(model);
        await FetchPscIndexName(model);
        ViewBag.farmNvzListCount = await BindNitrateVulnerableZones(model);
        List<CommonResponse> grassManagements = await _fieldLogic.GetGrassManagementOptions();
        ViewBag.GrassManagementOption = grassManagements?.FirstOrDefault(x => x.Id == model.PreviousCroppings.GrassManagementOptionID)?.Name;

        List<CommonResponse> soilNitrogenSupplyItems = await _fieldLogic.GetSoilNitrogenSupplyItems();
        ViewBag.SoilNitrogenSupplyItem = soilNitrogenSupplyItems?.FirstOrDefault(x => x.Id == model.PreviousCroppings.SoilNitrogenSupplyItemID)?.Name;
        ViewData["ModelStateErrors"] = ModelState;
        return View(_checkAnswerActionName, model);
    }
    private async Task FetchSelectedNVZName(FieldViewModel model)
    {
        var nvzActionPrograms = await _farmLogic.FetchNvzActionProgramsByCountryIdAsync(model.FarmRB209CountryID ?? 0);
        ViewBag.SelectNvz = nvzActionPrograms?.FirstOrDefault(c => c.NvzId == model.NVZProgrammeID)?.NvzName;
    }

    private async Task FetchMethodologyName(FieldViewModel model)
    {
        int phosphorusId = 1;
        (List<NutrientResponseWrapper> nutrients, Error? error) = await _fieldLogic.FetchNutrientsAsync();
        if (nutrients != null && nutrients.Count > 0)
        {
            var phosphorusNutrient = nutrients.FirstOrDefault(a => a.nutrient.Equals(Resource.lblPhosphate));
            if (phosphorusNutrient != null)
            {
                phosphorusId = phosphorusNutrient.nutrientId;
            }
            (SoilMethologiesResponse? soilMethology, error) = await _soilService.FetchSoilMethodologyNameByNutrientIdAndMethodologyId(phosphorusId, model.SoilAnalyses.PhosphorusMethodologyID ?? 0);
            if (soilMethology != null && error == null)
            {
                ViewBag.MethodologyName = soilMethology.methodology;
            }
        }
    }
    private async Task FetchPscIndexName(FieldViewModel model)
    {
        CommonResponse? pscIndexData = await _fieldLogic.FetchPscIndexById(model.PscIndexID ?? 0);
        if (pscIndexData != null)
        {
            ViewBag.PscIndexName = pscIndexData.Name;
        }
    }

    private void ValidateCheckAnwser(FieldViewModel model, bool isAddMode)
    {
        ValidateGrassJourneyFields(model);

        if (model.RecentSoilAnalysisQuestion != null && model.RecentSoilAnalysisQuestion.Value && isAddMode)
        {
            ValidateSoilAnalysis(model);
        }
        ValidateFieldProperties(model);
    }

    private void ValidateFieldProperties(FieldViewModel model)
    {
        if (model.TotalArea == null || model.TotalArea == 0)
        {
            ModelState.AddModelError(_totalAreaModelStateKey, Resource.MsgEnterTotalFieldArea);
        }
        if (model.TotalArea != null && model.TotalArea < 0)
        {
            ModelState.AddModelError(_totalAreaModelStateKey, Resource.MsgEnterANumberWhichIsGreaterThanZero);
        }
        if (model.CroppedArea == null || model.CroppedArea == 0)
        {
            ModelState.AddModelError(_croppedAreaModelStateKey, Resource.MsgEnterTheCroppedArea);
        }
        if (model.CroppedArea != null && model.CroppedArea < 0)
        {
            ModelState.AddModelError(_croppedAreaModelStateKey, Resource.MsgEnterANumberWhichIsGreaterThanZero);
        }

        if (model.CroppedArea > model.TotalArea)
        {
            ModelState.AddModelError(_croppedAreaModelStateKey, Resource.MsgCroppedAreaIsGreaterThanTotalArea);
        }
        if (model.CroppedArea != null && model.CroppedArea < 0)
        {
            ModelState.AddModelError(_croppedAreaModelStateKey, Resource.MsgEnterANumberWhichIsGreaterThanZero);
        }

        if (model.ManureNonSpreadingArea > model.TotalArea)
        {
            ModelState.AddModelError(_manureNonSpreadingAreaModelStateKey, Resource.MsgManureNonSpreadingAreaIsGreaterThanTotalArea);
        }

        if (model.ManureNonSpreadingArea != null && model.ManureNonSpreadingArea < 0)
        {
            ModelState.AddModelError(_manureNonSpreadingAreaModelStateKey, Resource.MsgEnterANumberWhichIsGreaterThanZero);
        }

    }
    private void ValidateSoilAnalysis(FieldViewModel model)
    {
        if (model.IsSoilReleasingClay && !model.SoilReleasingClay.HasValue)
        {
            ModelState.AddModelError("SoilReleasingClay", Resource.MsgSoilReleasingClayNotSet);
        }
        if (!model.SoilAnalyses.Date.HasValue)
        {
            ModelState.AddModelError("SoilAnalyses.Date", string.Format(Resource.lblDateSampleTaken, model.Name));
        }
        if (!model.SoilAnalyses.SulphurDeficient.HasValue)
        {
            ModelState.AddModelError("SoilAnalyses.SulphurDeficient", Resource.lblSoilDeficientInSulpurForCheckAnswerNotset);
        }

        if (model.SoilAnalyses.SoilNutrientValueType.HasValue)
        {
            if (model.SoilAnalyses.SoilNutrientValueType.Value == (int)NMP.Commons.Enums.SoilNutrientValueType.Miligram &&
                (!model.SoilAnalyses.PH.HasValue && !model.SoilAnalyses.Potassium.HasValue &&
                    !model.SoilAnalyses.Phosphorus.HasValue && !model.SoilAnalyses.Magnesium.HasValue))
            {
                ValidateSoilAnalysisMgValues(model.SoilAnalyses);
            }
            else if (model.SoilAnalyses.SoilNutrientValueType.Value == (int)NMP.Commons.Enums.SoilNutrientValueType.Index &&
                !model.SoilAnalyses.PH.HasValue && string.IsNullOrWhiteSpace(model.PotassiumIndexValue) &&
                    !model.SoilAnalyses.MagnesiumIndex.HasValue && !model.SoilAnalyses.PhosphorusIndex.HasValue)
            {
                ValidateSoilAnalysisIndexValues(model);
            }
            else if (model.SoilAnalyses.SoilNutrientValueType.Value == (int)NMP.Commons.Enums.SoilNutrientValueType.Status &&
               !model.SoilAnalyses.PH.HasValue && string.IsNullOrWhiteSpace(model.SoilAnalyses.PotassiumStatus) &&
                   string.IsNullOrWhiteSpace(model.SoilAnalyses.PhosphorusStatus) && string.IsNullOrWhiteSpace(model.SoilAnalyses.MagnesiumStatus))
            {
                ValidateSoilAnalysisIndexValues(model);
            }
        }
        else
        {
            ModelState.AddModelError("IsSoilNutrientValueTypeIndex", Resource.MsgNutrientValueTypeForCheckAnswereNotSet);
        }
    }

    private void ValidateSoilAnalysisIndexValues(FieldViewModel model)
    {
        if (!model.SoilAnalyses.PH.HasValue)
        {
            ModelState.AddModelError("SoilAnalyses.PH", Resource.MsgPhNotSet);
        }
        if (string.IsNullOrWhiteSpace(model.PotassiumIndexValue))
        {
            ModelState.AddModelError(_potassiumIndexValue, Resource.MsgPotassiumIndexNotSet);
        }
        if (!model.SoilAnalyses.PhosphorusIndex.HasValue)
        {
            ModelState.AddModelError(_phosphorusIndexValue, Resource.MsgPhosphorusIndexNotSet);
        }
        if (!model.SoilAnalyses.MagnesiumIndex.HasValue)
        {
            ModelState.AddModelError(_magnesiumIndexValue, Resource.MsgMagnesiumIndexNotSet);
        }
    }

    private void ValidateGrassJourneyFields(FieldViewModel model)
    {
        bool? hasGrass = model.PreviousCroppings.HasGrassInLastThreeYear;
        if (model.FarmRB209CountryID != (int)NMP.Commons.Enums.RB209Country.Scotland)
        {
            ValidateGrassJourneyFieldsForEngland(model, hasGrass);
        }
        else
        {
            PreviousCropping? prevCroppingDataForScotland = null;
            if (!string.IsNullOrWhiteSpace(model.EncryptedFieldId)&&model.LastHarvestYear!=null)
            {
                int decrptedFieldId = Convert.ToInt32(_fieldDataProtector.Unprotect(model.EncryptedFieldId));
                (prevCroppingDataForScotland, _) =  _previousCroppingLogic.FetchDataByFieldIdAndYear(decrptedFieldId, model.LastHarvestYear.Value).GetAwaiter().GetResult();
            }
            if (hasGrass.HasValue || (prevCroppingDataForScotland == null && model.LastHarvestYear != null))
            {
                ValidateCropGroupOrCropType(model);
            }
        }
    }

    private void ValidateGrassJourneyFieldsForEngland(FieldViewModel model, bool? hasGrass)
    {
        if (ViewBag.NoNeedToShowPreviousCroppingDetail == null && (!hasGrass.HasValue))
        {
            ModelState.AddModelError("HasGrassInLastThreeYear", string.Format(_stringFormat, string.Format(Resource.lblHasBeenUsedForGrassInAnyOfTheLast3Year, model.Name), Resource.lblNotSet));
        }
        else if (model.PreviousCroppings != null && (hasGrass.HasValue && !hasGrass.Value))
        {
            ValidateCropGroupOrCropType(model);
        }
        else if (model.PreviousCroppings != null && (hasGrass.HasValue && hasGrass.Value))
        {
            if (model.PreviousGrassYears != null && model.LastHarvestYear != null && !model.PreviousGrassYears.Contains(model.LastHarvestYear.Value))
            {
                ValidateCropGroupOrCropType(model);
            }
            ValidateGrassProperties(model);
        }
    }

    private void ValidateGrassProperties(FieldViewModel model)
    {
        if (model.PreviousGrassYears == null)
        {
            ModelState.AddModelError("PreviousGrassYears", string.Format(_stringFormat, string.Format(Resource.lblInWhichYearsWasUsedForGrass, model.Name), Resource.lblNotSet));
        }
        if (model.PreviousCroppings.GrassManagementOptionID == null)
        {
            ModelState.AddModelError("PreviousCroppings.GrassManagementOptionID", string.Format(_stringFormat, Resource.lblHowWasTheGrassTypicallyManagedEachYear, Resource.lblNotSet));
        }

        if (model.PreviousCroppings.HasGreaterThan30PercentClover == null)
        {
            ModelState.AddModelError("PreviousCroppings.HasGreaterThan30PercentClover", string.Format(_stringFormat, string.Format(Resource.lblDoesFieldTypicallyHaveMoreThan30PercentClover, model.Name), Resource.lblNotSet));
        }
        else if ((!model.PreviousCroppings.HasGreaterThan30PercentClover.Value) && model.PreviousCroppings.SoilNitrogenSupplyItemID == null)
        {
            ModelState.AddModelError("PreviousCroppings.SoilNitrogenSupplyItemID", string.Format(_stringFormat, string.Format(Resource.lblHowMuchNitrogenHasBeenAppliedToFieldEachYear, model.Name), Resource.lblNotSet));
        }
    }
    private void ValidateCropGroupOrCropType(FieldViewModel model)
    {
        if (!model.CropGroupId.HasValue)
        {
            ModelState.AddModelError("CropGroupId", string.Format(_stringFormat, string.Format(Resource.lblWhatWasThePreviousCropGroupForCheckAnswere, model.LastHarvestYear), Resource.lblNotSet));
        }
        if (!model.CropTypeID.HasValue)
        {
            ModelState.AddModelError("CropTypeID", string.Format(_stringFormat, string.Format(Resource.lblWhatWasThePreviousCropTypeForCheckAnswere, model.LastHarvestYear), Resource.lblNotSet));
        }
    }
    private void ValidateSoilAnalysisMgValues(SoilAnalysis model)
    {
        if (!model.PH.HasValue)
        {
            ModelState.AddModelError("SoilAnalyses.PH", Resource.MsgPhNotSet);
        }
        if (!model.Potassium.HasValue)
        {
            ModelState.AddModelError(_soilAnalysesPotassiumValue, Resource.MsgPotassiumNotSet);
        }
        if (!model.Phosphorus.HasValue)
        {
            ModelState.AddModelError(_soilAnalysesPhosphorusValue, Resource.MsgPhosphorusNotSet);
        }
        if (!model.Magnesium.HasValue)
        {
            ModelState.AddModelError(_soilAnalysesMagnesiumValue, Resource.MsgMagnesiumNotSet);
        }
    }
    [HttpGet]
    public async Task<IActionResult> ManageFarmFields(string id, string? q, string? name, string? isDeleted, Guid? sessionId)
    {
        _logger.LogTrace($"Field Controller : ManageFarmFields() action called");
        FarmFieldsViewModel model = new FarmFieldsViewModel();
        if (sessionId.HasValue)
        {
            model.SessionId = sessionId.Value;
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            ViewBag.Success = true;
        }
        else
        {
            ViewBag.Success = false;
        }
        if (!string.IsNullOrWhiteSpace(isDeleted))
        {
            ViewBag.FieldName = _fieldDataProtector.Unprotect(name);
            ViewBag.IsDeleted = true;
        }

        if (!string.IsNullOrWhiteSpace(id))
        {
            int farmId = Convert.ToInt32(_farmDataProtector.Unprotect(id));
            model.Fields = await _fieldLogic.FetchFieldsByFarmId(farmId);

            if (model.Fields != null && model.Fields.Count > 0)
            {
                model.Fields.ForEach(x => x.EncryptedFieldId = _fieldDataProtector.Protect(x.ID.ToString()));
            }
            (FarmResponse? farm, _) = await _farmLogic.FetchFarmByIdAsync(farmId);
            if (farm != null)
            {
                model.FarmName = farm.Name;
                ViewBag.NMPTFarmId = id;
                ViewBag.NMPTFarmName = farm.Name;
            }
            if (string.IsNullOrWhiteSpace(isDeleted) && name != null)
            {
                model.FieldName = _farmDataProtector.Unprotect(name);
            }

            ViewBag.FieldsList = model.Fields;
            model.EncryptedFarmId = id;
        }
        _fieldLogic.RemoveFieldDataFromSession(model.SessionId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ManageFarmFields(FieldViewModel field)
    {
        _logger.LogTrace("Field Controller : ManageFarmFields() post action called");
        BindNMPTFarmIdAndNameForNavigation(field);
        if (ModelState.IsValid)
        {
            await Task.FromResult(RedirectToAction(_manageFarmFieldsActionName));
        }
        return await Task.FromResult(RedirectToAction(_manageFarmFieldsActionName));
    }

    [HttpGet]
    public async Task<IActionResult> FieldSoilAnalysisDetail(string farmId, string fieldId, string? q, string? r, string? s, string? t, Guid? sessionId)//id encryptedFieldId,farmID=EncryptedFarmID,q=success,r=FiedlOrSoilAnalysis,s=soilUpdateOrSave
    {
        _logger.LogTrace("Field Controller : FieldSoilAnalysisDetail() action called");

        _soilAnalysisLogic.RemoveSoilAnalysisBeforeUpdateFromSession(sessionId);
        _fieldLogic.RemoveFieldDataFromSession(sessionId);
        _fieldLogic.RemoveFieldDataBeforeUpdateFromSession(sessionId);
        _soilAnalysisLogic.RemoveSoilAnalysisDataFromSession(sessionId);
        _fieldLogic.RemoveFieldDataJourneySession(sessionId);


        FieldViewModel model = new FieldViewModel();
        Error? error = new Error();
        (error, int decryptedFieldId) = await FieldSoilAnalysisModelBinding(farmId, fieldId, t, model, error);
        List<SoilAnalysisResponse> soilAnalysisResponse = await SoilAnalysisListViewBag(decryptedFieldId);
        await BindSuccessViewBag(q, r, s, model, soilAnalysisResponse);
        ViewBag.EncryptedFieldName = _fieldDataProtector.Protect(model.Name);
        ViewBag.EncryptedFarmName = _farmDataProtector.Protect(model.FarmName);

        await FetchSelectedNVZName(model);
        await FetchPscIndexName(model);
        ViewBag.farmNvzListCount = await BindNitrateVulnerableZones(model);
        BindNMPTFarmIdAndNameForNavigation(model);
        return View(model);

    }

    private async Task BindSuccessViewBag(string? q, string? r, string? s, FieldViewModel model, List<SoilAnalysisResponse> soilAnalysisResponse)
    {
        if (!string.IsNullOrWhiteSpace(q))
        {

            if (!string.IsNullOrWhiteSpace(r))
            {
                string statusFor = _fieldDataProtector.Unprotect(r);
                if (!string.IsNullOrWhiteSpace(statusFor))
                {
                    await SetSuccessContent(q, s, model, soilAnalysisResponse, statusFor);

                }
            }

        }
        else
        {
            ViewBag.Success = null;
        }


    }

    private async Task SetSuccessContent(string q, string? s, FieldViewModel model, List<SoilAnalysisResponse> soilAnalysisResponse, string statusFor)
    {
        if (statusFor == Resource.lblField)
        {
            ViewBag.Success = Resource.lblTrue;
            ViewBag.SuccessMsgContent = string.Format(Resource.lblYouHaveUpdated, model.Name);
            ViewBag.SuccessMsgContentLink = Resource.MsgCheckYourNutrientRecommendations;
        }
        else if (statusFor == Resource.lblSoilAnalysis)
        {
            if (_soilAnalysisDataProtector.Unprotect(q) == Resource.lblFalse)
            {
                ViewBag.Success = Resource.lblFalse;
                ViewBag.Error = Resource.MsgSoilAnalysisCouldNotAdded;
            }
            else
            {
                ViewBag.Success = Resource.lblTrue;
                if (!string.IsNullOrWhiteSpace(s) && _soilAnalysisDataProtector.Unprotect(s) == Resource.lblAdd)
                {
                    ViewBag.SuccessMsgContent = string.Format(Resource.lblYouHaveAddedANewSoilAnalysisForFieldName, model.Name);
                }
                else if (!string.IsNullOrWhiteSpace(s) && _soilAnalysisDataProtector.Unprotect(s) == Resource.lblUpdate)
                {
                    ViewBag.SuccessMsgContent = string.Format(Resource.lblYouHaveUpdatedASoilAnalysisForFieldName, model.Name);
                }
                else if (!string.IsNullOrWhiteSpace(s) && _soilAnalysisDataProtector.Unprotect(s) == Resource.lblRemove)
                {
                    ViewBag.SuccessMsgContent = string.Format(Resource.lblYouHaveRemovedASoilAnalysisForFieldName, model.Name);
                }
                List<Crop> crop = (await _fieldLogic.FetchCropsByFieldId(model.ID.Value)).ToList();
                GetSuccessMessage(s, soilAnalysisResponse, crop);
            }
        }
    }

    void GetSuccessMessage(string? s, List<SoilAnalysisResponse> soilAnalysisResponse, List<Crop> crop)
    {
        if (crop != null && crop.Count > 0)
        {

            if (soilAnalysisResponse.Count > 0)
            {
                SuccessMessageWithSoilAnalysis(s, soilAnalysisResponse, crop);
            }
            else if (!string.IsNullOrWhiteSpace(s) && (_soilAnalysisDataProtector.Unprotect(s) == Resource.lblUpdate || _soilAnalysisDataProtector.Unprotect(s) == Resource.lblRemove))
            {
                ViewBag.SuccessMsgAdditionalContent = string.Format(Resource.lblThisMayChangeYourNutrientRecommendations);
                ViewBag.SuccessMsgAdditionalContentSecondForUpdate = string.Format(Resource.lblCropPlan);
                ViewBag.SuccessMsgAdditionalContentThird = Resource.lblToSeeItsRecommendations;
            }

        }


    }

    void SuccessMessageWithSoilAnalysis(string? s, List<SoilAnalysisResponse> soilAnalysisResponse, List<Crop> crop)
    {
        bool anyPlan = crop.Any(x => x.Year >= (soilAnalysisResponse.FirstOrDefault()?.Year ?? 0));
        if (anyPlan)
        {

            var soil = soilAnalysisResponse.FirstOrDefault();
            if (crop.Count > 0 && soil != null)
            {
                var matchedCrop = crop.FirstOrDefault(x => x.Year >= soil.Year);

                if (matchedCrop != null)
                {
                    int cropYear = matchedCrop.Year;
                    ViewBag.CropYear = _farmDataProtector.Protect(cropYear.ToString());

                }
            }

            if (!string.IsNullOrWhiteSpace(s) && _soilAnalysisDataProtector.Unprotect(s) == Resource.lblAdd)
            {
                ViewBag.SuccessMsgAdditionalContent = Resource.lblNutrientRecommendationsWillBeBasedOnTheLatest;
            }
            else
            {
                ViewBag.SuccessMsgAdditionalContent = string.Format(Resource.lblThisMayChangeYourNutrientRecommendations);
            }

            if (!string.IsNullOrWhiteSpace(s) && _soilAnalysisDataProtector.Unprotect(s) == Resource.lblAdd)
            {
                ViewBag.SuccessMsgAdditionalContentSecondForAdd = Resource.lblCheckYourCropPlans;
                ViewBag.SuccessMsgAdditionalContentThird = Resource.lblToSeeYourRecommendations;
            }
            else
            {
                ViewBag.SuccessMsgAdditionalContentSecondForUpdate = string.Format(Resource.lblCropPlan);
                ViewBag.SuccessMsgAdditionalContentThird = Resource.lblToSeeItsRecommendations;
            }

        }
    }
    async Task<(Error error, int decryptedFieldId)> FieldSoilAnalysisModelBinding(string farmId, string fieldId, string? t, FieldViewModel model, Error error)
    {
        (FarmResponse? farm, error) = await _farmLogic.FetchFarmByIdAsync(Convert.ToInt32(_farmDataProtector.Unprotect(farmId)));
        int decryptedFieldId = Convert.ToInt32(_fieldDataProtector.Unprotect(fieldId));
        var field = await _fieldLogic.FetchFieldByFieldId(decryptedFieldId);
        List<Crop> cropPlans = await _fieldLogic.FetchCropsByFieldId(decryptedFieldId);
        List<PreviousCroppingData> prevCroppings = new List<PreviousCroppingData>();

        model.FarmRB209CountryID = farm?.RB209CountryID;
        bool isPreviousCroppingBindRequired = false;
        (error, prevCroppings, isPreviousCroppingBindRequired) = await IsPreviousCroppingBindRequiredSetFlag(model, error, decryptedFieldId, cropPlans, prevCroppings, isPreviousCroppingBindRequired);
        int oldestYearWithPlan = cropPlans.Any() ? cropPlans.Min(cp => cp.Year) : (model.LastHarvestYear ?? 0) + 1;
        model.LastHarvestYear = oldestYearWithPlan - 1;
        if (isPreviousCroppingBindRequired)
        {
            if (model.FarmRB209CountryID != (int)NMP.Commons.Enums.RB209Country.Scotland)
            {
                (prevCroppings, error) = await _previousCroppingLogic.FetchDataByFieldId(decryptedFieldId, oldestYearWithPlan);
                await PreviousCroppingViewBagBind(model, error, cropPlans, prevCroppings);

            }
            else
            {
                model.LastHarvestYear = cropPlans.Any() ? cropPlans.Min(cp => cp.Year) - 1 : (model.LastHarvestYear ?? 0);
                error = await BindingPreviousCroppingDataForScotland(model, error, decryptedFieldId);
            }
        }
        model.Name = field.Name;
        model.TotalArea = field.TotalArea ?? 0;
        model.CroppedArea = field.CroppedArea ?? 0;
        model.ManureNonSpreadingArea = field.ManureNonSpreadingArea ?? 0;
        model.SoilReleasingClay = field.SoilReleasingClay ?? false;
        model.IsWithinNVZ = field.IsWithinNVZ ?? false;
        model.IsAbove300SeaLevel = field.IsAbove300SeaLevel ?? false;

        if (!string.IsNullOrWhiteSpace(t))
        {
            model.HarvestYear = Convert.ToInt32(_farmDataProtector.Unprotect(t));
            model.EncryptedHarvestYear = t;
        }
        else
        {
            model.HarvestYear = null;
            model.EncryptedHarvestYear = null;
        }
        model.EncryptedFieldId = fieldId;
        model.ID = decryptedFieldId;
        model.FarmRB209CountryID = farm?.RB209CountryID;
        model.SoilOverChalk = field.SoilOverChalk;
        model.PscIndexID = field.PscIndexID;
        model.NVZProgrammeID = field.NVZProgrammeID;
        if (farm != null)
        {
            model.IsWithinNVZForFarm = farm.NVZFields == (int)NMP.Commons.Enums.NvzFields.SomeFieldsInNVZ;
            model.IsAbove300SeaLevelForFarm = farm.FieldsAbove300SeaLevel == (int)NMP.Commons.Enums.NvzFields.SomeFieldsInNVZ;
        }
        else
        {
            model.IsWithinNVZForFarm = false;
            model.IsAbove300SeaLevelForFarm = false;
        }
        List<SoilTypesResponse> soilTypes = await _fieldLogic.FetchSoilTypes();
        SoilReleasingClayViewBag(model, field, soilTypes);
        model.EncryptedFarmId = farmId;
        model.FarmName = farm?.Name;
        return (error, decryptedFieldId);
    }

    private async Task<Error> BindingPreviousCroppingDataForScotland(FieldViewModel model, Error error, int decryptedFieldId)
    {
        (PreviousCropping? prevCroppingData, error) = await _previousCroppingLogic.FetchDataByFieldIdAndYear(decryptedFieldId, model.LastHarvestYear.Value);
        if (prevCroppingData != null)
        {
            model.PreviousCroppings = prevCroppingData;
            model.CropGroupId = prevCroppingData.CropGroupID;


            model.CropTypeID = prevCroppingData.CropTypeID;

            if (model.CropGroupId != null && model.CropTypeID != null)
            {
                model.CropGroup = await _fieldLogic.FetchCropGroupById(model.CropGroupId.Value);
                model.CropType = await _fieldLogic.FetchCropTypeById(model.CropTypeID.Value);
            }
        }

        return error;
    }

    async Task<List<SoilAnalysisResponse>> SoilAnalysisListViewBag(int decryptedFieldId)
    {
        List<SoilAnalysisResponse> soilAnalysisResponse = (await _fieldLogic.FetchSoilAnalysisByFieldId(decryptedFieldId, Resource.lblFalse)).OrderByDescending(x => x.CreatedOn).ToList();

        if (soilAnalysisResponse.Count > 0)
        {
            soilAnalysisResponse.ForEach(m => m.EncryptedSoilAnalysisId = _fieldDataProtector.Protect(m.ID.ToString()));
            ViewBag.SoilAnalysisList = soilAnalysisResponse;
        }

        return soilAnalysisResponse;
    }
    private async Task PreviousCroppingViewBagBind(FieldViewModel model, Error error, List<Crop> cropPlans, List<PreviousCroppingData> prevCroppings)
    {
        if (string.IsNullOrWhiteSpace(error?.Message))
        {
            List<int> previousYears = new List<int>();

            List<PreviousCroppingData> grassCroppings = prevCroppings.Where(x => x.CropTypeID == (int)NMP.Commons.Enums.CropTypes.Grass).ToList();
            foreach (var item in grassCroppings)
            {
                previousYears.Add(item.HarvestYear ?? 0);
            }

            model.PreviousGrassYears = previousYears;
            await PrevCroppingExcludingPlans(cropPlans, prevCroppings);

            bool? hasGrassInLastThreeYear = null;

            if (grassCroppings.Count > 0)
            {
                //grass
                model.IsPreviousYearGrass = grassCroppings.Any(x => x.HarvestYear == model.LastHarvestYear);
                model.PreviousCroppings = grassCroppings[0];
                hasGrassInLastThreeYear = true;
            }
            else
            {
                //arable
                model.IsPreviousYearGrass = false;
                hasGrassInLastThreeYear = false;
                if (model.PreviousCroppingsList.Count > 0)
                {
                    model.PreviousCroppings.HasGrassInLastThreeYear = false;
                }
                else
                {
                    model.PreviousCroppings.HasGrassInLastThreeYear = null;
                }
            }
            model.CropGroupId = prevCroppings.FirstOrDefault(x => x.CropTypeID != (int)NMP.Commons.Enums.CropTypes.Grass)?.CropGroupID;
            model.CropTypeID = prevCroppings.FirstOrDefault(x => x.CropTypeID != (int)NMP.Commons.Enums.CropTypes.Grass)?.CropTypeID;
            model.CropInfo1 = prevCroppings.FirstOrDefault(x => x.CropTypeID == (int)NMP.Commons.Enums.CropTypes.FodderBeet)?.CropInfo1;

            if (model.CropGroupId != null && model.CropTypeID != null)
            {
                model.CropGroup = await _fieldLogic.FetchCropGroupById(model.CropGroupId.Value);
                model.CropType = await _fieldLogic.FetchCropTypeById(model.CropTypeID.Value);
                await BindCropInfoViewBag(model);
            }
            ViewBag.HasGrassInLastThreeYear = hasGrassInLastThreeYear;
            if (hasGrassInLastThreeYear == true)
            {
                await GrassManagementSoilNitrogenSupplyViewBag(prevCroppings);
            }

        }


    }

    private async Task BindCropInfoViewBag(FieldViewModel model)
    {
        if (model.CropTypeID == (int)NMP.Commons.Enums.CropTypes.FodderBeet && model.FarmRB209CountryID == (int)NMP.Commons.Enums.FarmCountry.Scotland)
        {
            List<CropInfoOneResponse> cropInfoOneList = await _cropLogic.FetchCropInfoOneByCropTypeId(model.CropTypeID ?? 0, model.FarmRB209CountryID);
            ViewBag.CropInfoOneList = cropInfoOneList.OrderBy(c => c.CountryId);
            ViewBag.CropInfo1Name = cropInfoOneList.Where(x => x.CropInfo1Id == model.CropInfo1).Select(x => x.CropInfo1Name).FirstOrDefault();
            ViewBag.CropInfoOneQuestion = await _cropLogic.FetchCropInfoOneQuestionByCropTypeId(model.CropTypeID ?? 0, model.FarmRB209CountryID ?? 1);
        }
    }

    async Task PrevCroppingExcludingPlans(List<Crop> cropPlans, List<PreviousCroppingData> prevCroppings)
    {
        List<PreviousCroppingData> previousCroppingsExcludePlan = prevCroppings.Where(pc => !cropPlans.Any(cp => cp.Year == pc.HarvestYear)).ToList();

        var tasks = previousCroppingsExcludePlan.Select(async pc => new
        {
            pc.ID,
            pc.FieldID,
            pc.CropGroupID,
            pc.CropTypeID,
            pc.HasGrassInLastThreeYear,
            pc.HarvestYear,
            pc.LayDuration,
            pc.GrassManagementOptionID,
            pc.HasGreaterThan30PercentClover,
            pc.SoilNitrogenSupplyItemID,
            pc.CreatedOn,
            pc.CreatedByID,
            pc.ModifiedOn,
            pc.ModifiedByID,
            CropTypeName = await _fieldLogic.FetchCropTypeById(pc.CropTypeID ?? 0)
        }).ToList();

        ViewBag.PreviousCroppingsList = (await Task.WhenAll(tasks)).OrderByDescending(x => x.HarvestYear).ToList();

        if (tasks.Count > 0)
        {
            var completedTasks = (await Task.WhenAll(tasks)).OrderByDescending(x => x.HarvestYear).ToList();
            var hasGrass = completedTasks.Any(t => t.CropTypeID == (int)NMP.Commons.Enums.CropTypes.Grass);
            int maxYear = completedTasks.Where(x => x.HarvestYear.HasValue).Max(x => x.HarvestYear.Value);
            if (hasGrass)
            {
                ViewBag.PreviousCroppingsList = completedTasks.Where(x => x.CropTypeID == (int)NMP.Commons.Enums.CropTypes.Grass || x.HarvestYear == maxYear).ToList();
            }
            else
            {

                ViewBag.PreviousCroppingsList = completedTasks.Where(x => x.HarvestYear.HasValue && x.HarvestYear.Value == maxYear).ToList();
            }
        }
    }
    private void SoilReleasingClayViewBag(FieldViewModel model, Field field, List<SoilTypesResponse> soilTypes)
    {
        if (soilTypes != null && soilTypes.Count > 0)
        {
            SoilTypesResponse? soilType = soilTypes.FirstOrDefault(x => x.SoilTypeId == field.SoilTypeID);
            model.SoilType = !string.IsNullOrWhiteSpace(soilType?.SoilType) ? soilType.SoilType : string.Empty;
            model.SoilTypeID = field.SoilTypeID;
            if (soilType != null && soilType.KReleasingClay)
            {
                ViewBag.IsSoilReleasingClay = true;
            }
            else
            {
                ViewBag.IsSoilReleasingClay = false;
            }
            if (model.SoilTypeID == (int)NMP.Commons.Enums.SoilTypeEngland.Shallow)
            {
                ViewBag.IsSoilOverChalk = true;
            }
            else
            {
                ViewBag.IsSoilOverChalk = false;
            }
        }
    }

    async Task GrassManagementSoilNitrogenSupplyViewBag(List<PreviousCroppingData> prevCroppings)
    {
        List<CommonResponse> grassManagements = await _fieldLogic.GetGrassManagementOptions();
        ViewBag.GrassManagementOption = grassManagements?.FirstOrDefault(x => x.Id == prevCroppings
                 .Where(pc => pc.CropTypeID == (int)NMP.Commons.Enums.CropTypes.Grass)
                 .Select(pc => pc.GrassManagementOptionID)
                 .FirstOrDefault())?.Name;


        List<CommonResponse> soilNitrogenSupplyItems = await _fieldLogic.GetSoilNitrogenSupplyItems();
        ViewBag.SoilNitrogenSupplyItem = soilNitrogenSupplyItems?.FirstOrDefault(x =>
              x.Id == prevCroppings
                .Where(pc => pc.CropTypeID == (int)NMP.Commons.Enums.CropTypes.Grass)
                .Select(pc => pc.SoilNitrogenSupplyItemID)
                .FirstOrDefault())?.Name;
    }
    private async Task<(Error error, List<PreviousCroppingData> prevCroppings, bool isPreviousCroppingBindRequired)> IsPreviousCroppingBindRequiredSetFlag(FieldViewModel model, Error error, int decryptedFieldId, List<Crop> cropPlans, List<PreviousCroppingData> prevCroppings, bool isPreviousCroppingBindRequired)
    {
        if (!cropPlans.Any())
        {
            (prevCroppings, error) = await _previousCroppingLogic.FetchDataByFieldId(decryptedFieldId, null);
            if (string.IsNullOrWhiteSpace(error?.Message) && prevCroppings.Count > 0)
            {
                model.LastHarvestYear = prevCroppings.Max(p => p.HarvestYear);
            }
            isPreviousCroppingBindRequired = true;
        }
        else
        {
            isPreviousCroppingBindRequired = CheckPreviousCroppingNeedToShow(cropPlans, isPreviousCroppingBindRequired, model.FarmRB209CountryID.Value);

        }

        return (error, prevCroppings, isPreviousCroppingBindRequired);
    }

    private bool CheckPreviousCroppingNeedToShow(List<Crop> cropPlans, bool isPreviousCroppingBindRequired, int rb209CountryId)
    {
        List<int> yearsToCheck = YearsToCheck(cropPlans);
        int highestYearOfPlan = cropPlans.Max(cp => cp.Year) - 1;
        if (rb209CountryId != (int)NMP.Commons.Enums.RB209Country.Scotland)
        {
            if (cropPlans.Count(x => yearsToCheck.Contains(x.Year)) == 3)
            {
                ViewBag.NoNeedToShowPreviousCroppingDetail = true;
            }
            else
            {
                isPreviousCroppingBindRequired = true;
            }
        }
        else if (cropPlans.Count(x => x.Year == highestYearOfPlan) == 1)
        {
            ViewBag.NoNeedToShowPreviousCroppingDetail = true;
        }
        else
        {
            isPreviousCroppingBindRequired = true;
        }
        return isPreviousCroppingBindRequired;
    }

    [HttpGet]
    public IActionResult RecentSoilAnalysisQuestion(Guid sessionId)
    {
        _logger.LogTrace("Field Controller : RecentSoilAnalysisQuestion() action called");
        FieldViewModel? model = _fieldLogic.LoadFieldDataFromSession(sessionId);

        try
        {
            if (model == null)
            {
                _logger.LogTrace("Field Controller : RecentSoilAnalysisQuestion() action : No field data found in session.");
                return RedirectToDashboard();
            }
            BindNMPTFarmIdAndNameForNavigation(model);
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Field Controller : Exception in RecentSoilAnalysisQuestion() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData[_errorTempData] = ex.Message;
            return RedirectToAction("SoilType", new { sessionId = sessionId });
        }
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult RecentSoilAnalysisQuestion(FieldViewModel model)
    {
        _logger.LogTrace("Field Controller : RecentSoilAnalysisQuestion() post action called");
        if (model.RecentSoilAnalysisQuestion == null)
        {
            ModelState.AddModelError("RecentSoilAnalysisQuestion", Resource.MsgSelectAnOptionBeforeContinuing);
        }
        BindNMPTFarmIdAndNameForNavigation(model);
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            if (model.IsCheckAnswer)
            {
                FieldViewModel? fieldData = _fieldLogic.LoadFieldDataFromSession(model.SessionId);
                if (fieldData == null)
                {
                    _logger.LogTrace("Field Controller : RecentSoilAnalysisQuestion() post action : No field data found in session.");
                    return RedirectToDashboard();
                }

                if (fieldData.RecentSoilAnalysisQuestion != model.RecentSoilAnalysisQuestion)
                {
                    model.IsRecentSoilAnalysisQuestionChange = true;
                }
            }

            _fieldLogic.SetFieldDataToSession(model);

            if (model.RecentSoilAnalysisQuestion.HasValue && model.RecentSoilAnalysisQuestion.Value)
            {
                return RedirectToAction("SulphurDeficient", new { sessionId = model.SessionId });
            }
            else
            {
                model.SoilAnalyses.SulphurDeficient = null;
                model.SoilAnalyses.Date = null;
                model.SoilAnalyses.PH = null;
                model.SoilAnalyses.Phosphorus = null;
                model.SoilAnalyses.Magnesium = null;
                model.SoilAnalyses.Potassium = null;
                model.SoilAnalyses.PotassiumIndex = null;
                model.SoilAnalyses.MagnesiumIndex = null;
                model.SoilAnalyses.PhosphorusIndex = null;
                model.SoilAnalyses.SoilNutrientValueType = null;
                _fieldLogic.SetFieldDataToSession(model);

                if (model.IsCheckAnswer)
                {
                    return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
                }

                return RedirectToAction(_lastHarvestYearActionName, new { sessionId = model.SessionId });
            }
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Field Controller : Exception in RecentSoilAnalysisQuestion() post action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData[_errorTempData] = ex.Message;
            return View(model);
        }
    }

    [HttpGet]
    public IActionResult SoilOverChalk(Guid sessionId)
    {
        _logger.LogTrace("Field Controller : SoilOverChalk() action called");
        FieldViewModel? model = _fieldLogic.LoadFieldDataFromSession(sessionId);
        if (model == null)
        {
            _logger.LogTrace("Field Controller : SoilOverChalk() action : No field data found in session.");
            return RedirectToDashboard();
        }
        BindNMPTFarmIdAndNameForNavigation(model);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult SoilOverChalk(FieldViewModel field)
    {
        _logger.LogTrace($"Field Controller : SoilOverChalk() post action called");
        if (field.SoilOverChalk == null)
        {
            ModelState.AddModelError("SoilOverChalk", Resource.MsgSelectAnOptionBeforeContinuing);
        }
        BindNMPTFarmIdAndNameForNavigation(field);
        if (!ModelState.IsValid)
        {
            return View(field);
        }

        _fieldLogic.SetFieldDataToSession(field);

        if (field.IsCheckAnswer && (!field.IsRecentSoilAnalysisQuestionChange))
        {
            return RedirectToAction(_checkAnswerActionName, new { sessionId = field.SessionId });
        }

        if (!string.IsNullOrWhiteSpace(field.EncryptedIsUpdate))
        {
            return RedirectToAction(_updateFieldActionName, new { sessionId = field.SessionId });
        }

        return RedirectToAction(_recentSoilAnalysisQuestion, new { sessionId = field.SessionId });
    }

    private async Task<(Error error, PreviousCropping? prevCroppingDataForScotland)> BindingPreviousCropDataForUpdateFieldScotland(FieldViewModel model, Error error, int decrptedFieldId, PreviousCropping? prevCroppingDataForScotland)
    {
        (prevCroppingDataForScotland, error) = await _previousCroppingLogic.FetchDataByFieldIdAndYear(decrptedFieldId, model.LastHarvestYear.Value);
        if (prevCroppingDataForScotland != null)
        {
            model.PreviousCroppings = prevCroppingDataForScotland;
            model.CropGroupId = prevCroppingDataForScotland.CropGroupID;


            model.CropTypeID = prevCroppingDataForScotland.CropTypeID;

            if (model.CropGroupId != null && model.CropTypeID != null)
            {
                model.CropGroup = await _fieldLogic.FetchCropGroupById(model.CropGroupId.Value);
                model.CropType = await _fieldLogic.FetchCropTypeById(model.CropTypeID.Value);
            }
        }
        return (error, prevCroppingDataForScotland);
    }



    private async Task<(Error error, bool? hasGrassInLastThreeYear, int?, List<PreviousCroppingData> prevCroppings, PreviousCropping? prevCroppingDataForScotland)> BindPreviousCroppingDataForUpdateField(FieldViewModel model, List<Crop> cropPlans, Error error, bool? hasGrassInLastThreeYear, List<PreviousCroppingData> prevCroppings, bool isPreviousCroppingBindRequired, PreviousCropping? prevCroppingDataForScotland)
    {
        int decryptedFieldId = Convert.ToInt32(_fieldDataProtector.Unprotect(model.EncryptedFieldId));
        if (isPreviousCroppingBindRequired)
        {
            if (model.FarmRB209CountryID != (int)NMP.Commons.Enums.RB209Country.Scotland)
            {
                (error, hasGrassInLastThreeYear, prevCroppings) = await YearsForGrassAndArablePrevCrop(model, cropPlans, error, decryptedFieldId, prevCroppings);
            }
            else
            {
                int oldestYearWithPlan = cropPlans.Any() ? cropPlans.Min(cp => cp.Year) - 1 : (model.LastHarvestYear ?? 0);// farm.LastHarvestYear to model.LastHarvestYear

                model.LastHarvestYear = oldestYearWithPlan;
                (error, prevCroppingDataForScotland) = await BindingPreviousCropDataForUpdateFieldScotland(model, error, decryptedFieldId, prevCroppingDataForScotland);
            }
        }

        return (error, hasGrassInLastThreeYear, model.LastHarvestYear, prevCroppings, prevCroppingDataForScotland);
    }
    [HttpGet]
    public async Task<IActionResult> UpdateField(string? fieldId, string? farmId, Guid? sessionId)
    {
        _logger.LogTrace("Field Controller : UpdateField() action called");
        FieldViewModel model = new FieldViewModel();

        try
        {

            List<Crop> cropPlans = new List<Crop>();
            model.IsGrassLastThreeHarvestYearChange = false;
            if (!string.IsNullOrWhiteSpace(fieldId))
            {
                model.SessionId = sessionId ?? model.SessionId;
                model.EncryptedFieldId = fieldId;
                (cropPlans, Error error, bool? hasGrassInLastThreeYear, List<PreviousCroppingData> prevCroppings, bool isPreviousCroppingBindRequired) = await PreviousCroppingsByFieldId(fieldId, farmId, model);
                PreviousCropping? prevCroppingDataForScotland = null;
                (error, hasGrassInLastThreeYear, model.LastHarvestYear, prevCroppings, prevCroppingDataForScotland) = await BindPreviousCroppingDataForUpdateField(model, cropPlans, error, hasGrassInLastThreeYear, prevCroppings, isPreviousCroppingBindRequired, prevCroppingDataForScotland);

                await ModelInitialisationByFieldId(fieldId, farmId, model, cropPlans, hasGrassInLastThreeYear, prevCroppings, prevCroppingDataForScotland);

                _fieldLogic.SetFieldDataToSession(model);
            }
            else
            {
                model = _fieldLogic.LoadFieldDataFromSession(sessionId);
                cropPlans = await GetCropPlans(model, cropPlans);

                if (model == null)
                {
                    _logger.LogTrace("Field Controller : UpdateField() post action : No field data found in session.");
                    return RedirectToDashboard();
                }


                if (model.PreviousGrassYears == null)
                {
                    model.PreviousGrassYears = new List<int>();
                }
                if (model.FarmRB209CountryID != (int)NMP.Commons.Enums.RB209Country.Scotland)
                {
                    BindPreviousGrassesData(model);
                }
                ResetSoilOverChalkAndReleasingClay(model);
                _fieldLogic.SetFieldDataToSession(model);//get plans of field
                await FetchViewBegDataForUpdate(model, null, cropPlans, null, false);

            }
            await BindCropInfoViewBag(model);
            _fieldLogic.SetFieldDataBeforeUpdateToSession(model);

            BindNMPTFarmIdAndNameForNavigation(model);
        }
        catch (Exception ex)
        {
            TempData[_errorTempData] = ex.Message;
            return View(model);
        }
        await FetchSelectedNVZName(model);
        await FetchPscIndexName(model);
        ViewBag.farmNvzListCount = await BindNitrateVulnerableZones(model);
        return View(model);

    }
    [HttpPost]
    [ValidateAntiForgeryToken]

    public async Task<IActionResult> UpdateField(FieldViewModel model)
    {
        _logger.LogTrace("Field Controller : UpdateField() post action called");

        try
        {
            int fieldId = Convert.ToInt32(_fieldDataProtector.Unprotect(model.EncryptedFieldId));
            List<Crop> cropPlans = await _fieldLogic.FetchCropsByFieldId(fieldId);
            await FetchViewBegDataForUpdate(model, null, cropPlans, null, false);
            ValidateCheckAnwser(model, false);
            BindNMPTFarmIdAndNameForNavigation(model);
            if (!ModelState.IsValid)
            {
                await FetchSelectedNVZName(model);
                await FetchPscIndexName(model);
                ViewBag.farmNvzListCount = await BindNitrateVulnerableZones(model);

                ViewData["ModelStateErrors"] = ModelState;
                return View(model);
            }
            int userId = Convert.ToInt32(HttpContext.User.FindFirst("UserId")?.Value);

            bool onlyFieldUpdate = false;
            if (cropPlans.Any())
            {
                int highestYearOfPlan = cropPlans.Max(cp => cp.Year) - 1;
                List<int> yearsToCheck = YearsToCheck(cropPlans);
                bool isEnglandAndOnlyFieldUpdate = (model.FarmRB209CountryID != (int)NMP.Commons.Enums.RB209Country.Scotland && cropPlans.Count(x => yearsToCheck.Contains(x.Year)) == 3);
                bool isScotlandAndOnlyFieldUpdate = (model.FarmRB209CountryID == (int)NMP.Commons.Enums.RB209Country.Scotland && cropPlans.Count(x => x.Year == highestYearOfPlan) == 1);
                if (isEnglandAndOnlyFieldUpdate || isScotlandAndOnlyFieldUpdate)
                {
                    onlyFieldUpdate = true;
                }
            }

            Field field = new Field
            {
                SoilTypeID = model.SoilTypeID,
                NVZProgrammeID = model.NVZProgrammeID,
                Name = model.Name,
                LPIDNumber = model.LPIDNumber,
                NationalGridReference = model.NationalGridReference,
                OtherReference = model.OtherReference,
                TotalArea = model.TotalArea,
                CroppedArea = model.CroppedArea,
                ManureNonSpreadingArea = model.ManureNonSpreadingArea,
                SoilReleasingClay = model.SoilReleasingClay,
                SoilOverChalk = model.SoilOverChalk,
                IsWithinNVZ = model.IsWithinNVZ,
                IsAbove300SeaLevel = model.IsAbove300SeaLevel,
                IsActive = true,
                PscIndexID = model.PscIndexID,
                CreatedOn = model.CreatedOn,
                CreatedByID = model.CreatedByID,
                ModifiedOn = DateTime.Now,
                ModifiedByID = userId
            };
            if (!onlyFieldUpdate)
            {
                await BindPreviousCroppingsListForUpdateFieldScotland(model, fieldId);
            }
            Field? fieldResponse = null;
            Error? error = null;
            if (!onlyFieldUpdate)
            {

                FieldData fieldData = new FieldData
                {
                    Field = field,
                    PreviousCroppings = model.PreviousCroppingsList
                };
                (fieldResponse, error) =
                await _fieldLogic.UpdateFieldAsync(fieldData, fieldId);
            }
            else
            {
                field.ID = fieldId;
                (fieldResponse, error) =
                await _fieldLogic.UpdateFieldDataAsync(field);
            }


            if (string.IsNullOrWhiteSpace(error?.Message) && fieldResponse != null)
            {
                string success = _farmDataProtector.Protect(Resource.lblTrue);
                _fieldLogic.RemoveFieldDataFromSession(model.SessionId);
                _fieldLogic.RemoveFieldDataBeforeUpdateFromSession(model.SessionId);
                return RedirectToAction("FieldSoilAnalysisDetail", new { farmId = model.EncryptedFarmId, fieldId = model.EncryptedFieldId, q = success, r = _fieldDataProtector.Protect(Resource.lblField) });
            }
            else
            {
                TempData["UpdateFieldError"] = Resource.MsgWeCouldNotAddYourFieldPleaseTryAgainLater;
                return RedirectToAction(_updateFieldActionName, new { sessionId = model.SessionId });
            }
        }
        catch (Exception ex)
        {
            TempData[_errorTempData] = ex.Message;
            return RedirectToAction(_updateFieldActionName, new { sessionId = model.SessionId });
        }
    }

    private async Task BindPreviousCroppingsListForUpdateFieldScotland(FieldViewModel model, int fieldId)
    {
        if (model.FarmRB209CountryID == (int)NMP.Commons.Enums.RB209Country.Scotland)
        {
            (PreviousCropping? preCropping, _) = await _previousCroppingLogic.FetchDataByFieldIdAndYear(fieldId, model.LastHarvestYear.Value);
            var newPreviousCropping = new PreviousCroppingData
            {
                ID = preCropping != null ? preCropping.ID : null,
                FieldID = fieldId,
                CropGroupID = model.CropGroupId,
                CropTypeID = model.CropTypeID,
                HasGrassInLastThreeYear = false,
                HarvestYear = model.LastHarvestYear,
                LayDuration = null,
                GrassManagementOptionID = null,
                HasGreaterThan30PercentClover = null,
                SoilNitrogenSupplyItemID = null,
                CropInfo1 = model.CropTypeID == (int)NMP.Commons.Enums.CropTypes.FodderBeet ? model.CropInfo1 : null,
                PreviousGrassID = null,
                Action = preCropping != null ? (int)NMP.Commons.Enums.Action.Update : (int)NMP.Commons.Enums.Action.Insert
            };
            model.PreviousCroppingsList.Add(newPreviousCropping);
        }
    }



    async Task<List<Crop>> GetCropPlans(FieldViewModel model, List<Crop> cropPlans)
    {
        if (model != null && !string.IsNullOrWhiteSpace(model.EncryptedFieldId))
        {
            int decrptedFieldId = Convert.ToInt32(_fieldDataProtector.Unprotect(model.EncryptedFieldId));
            cropPlans = await _fieldLogic.FetchCropsByFieldId(decrptedFieldId);
        }

        return cropPlans;
    }
    async Task<(List<Crop> cropPlans, Error error, bool? hasGrassInLastThreeYear, List<PreviousCroppingData> prevCroppings, bool isPreviousCroppingBindRequired)> PreviousCroppingsByFieldId(string? fieldId, string farmId, FieldViewModel model)
    {
        (FarmResponse? farm, Error? error) = await _farmLogic.FetchFarmByIdAsync(Convert.ToInt32(_farmDataProtector.Unprotect(farmId)));
        int decrptedFieldId = Convert.ToInt32(_fieldDataProtector.Unprotect(fieldId));
        model.FarmRB209CountryID = farm?.RB209CountryID;
        //get plans of field
        List<Crop> cropPlans = await _fieldLogic.FetchCropsByFieldId(decrptedFieldId);
        bool? hasGrassInLastThreeYear = null;

        //get oldest plan
        List<PreviousCroppingData> prevCroppings = new List<PreviousCroppingData>();
        bool isPreviousCroppingBindRequired = false;
        if (!cropPlans.Any())
        {
            (prevCroppings, error) = await _previousCroppingLogic.FetchDataByFieldId(decrptedFieldId, null);
            if (string.IsNullOrWhiteSpace(error?.Message) && prevCroppings.Count > 0)
            {
                model.LastHarvestYear = prevCroppings.Max(p => p.HarvestYear);
            }
            isPreviousCroppingBindRequired = true;
        }
        else
        {
            isPreviousCroppingBindRequired = CheckPreviousCroppingNeedToShow(cropPlans, isPreviousCroppingBindRequired, model.FarmRB209CountryID.Value);
        }

        return (cropPlans, error, hasGrassInLastThreeYear, prevCroppings, isPreviousCroppingBindRequired);
    }

    private static List<int> YearsToCheck(List<Crop> cropPlans)
    {
        int highestYearOfPlan = cropPlans.Max(cp => cp.Year);
        List<int> yearsToCheck = new List<int> { highestYearOfPlan - 1, highestYearOfPlan - 2, highestYearOfPlan - 3 };
        return yearsToCheck;
    }

    async Task ModelInitialisationByFieldId(string? fieldId, string farmId, FieldViewModel model, List<Crop> cropPlans, bool? hasGrassInLastThreeYear, List<PreviousCroppingData> prevCroppings, PreviousCropping? previousCroppingForScotland)
    {
        int decrptedFieldId = Convert.ToInt32(_fieldDataProtector.Unprotect(fieldId));
        (FarmResponse? farm, _) = await _farmLogic.FetchFarmByIdAsync(Convert.ToInt32(_farmDataProtector.Unprotect(farmId)));
        var field = await _fieldLogic.FetchFieldByFieldId(decrptedFieldId);
        if (farm.RB209CountryID != (int)NMP.Commons.Enums.RB209Country.Scotland)
        {
            model.CropGroupId = prevCroppings.FirstOrDefault(x => x.CropTypeID != (int)NMP.Commons.Enums.CropTypes.Grass && x.HarvestYear == model.LastHarvestYear)?.CropGroupID;
            model.CropTypeID = prevCroppings.FirstOrDefault(x => x.CropTypeID != (int)NMP.Commons.Enums.CropTypes.Grass && x.HarvestYear == model.LastHarvestYear)?.CropTypeID;
        }
        else
        {
            model.CropGroupId = previousCroppingForScotland?.CropGroupID;
            model.CropTypeID = previousCroppingForScotland?.CropTypeID;
        }

        if (model.CropGroupId != null && model.CropTypeID != null)
        {
            model.CropGroup = await _fieldLogic.FetchCropGroupById(model.CropGroupId.Value);
            model.CropType = await _fieldLogic.FetchCropTypeById(model.CropTypeID.Value);
        }
        await FetchViewBegDataForUpdate(model, hasGrassInLastThreeYear, cropPlans, prevCroppings, true);
        model.Name = field.Name;
        model.TotalArea = field.TotalArea ?? 0;
        model.CroppedArea = field.CroppedArea ?? 0;
        model.ManureNonSpreadingArea = field.ManureNonSpreadingArea ?? 0;
        model.SoilReleasingClay = field.SoilReleasingClay ?? false;
        model.IsWithinNVZ = field.IsWithinNVZ ?? false;
        model.IsAbove300SeaLevel = field.IsAbove300SeaLevel ?? false;

        var soilType = await _fieldLogic.FetchSoilTypeById(field.SoilTypeID.Value);

        model.SoilType = !string.IsNullOrWhiteSpace(soilType) ? soilType : string.Empty;
        model.SoilTypeID = field.SoilTypeID;
        model.EncryptedFieldId = fieldId;
        model.ID = decrptedFieldId;
        model.SoilOverChalk = field.SoilOverChalk;
        model.FarmID = Convert.ToInt32(_farmDataProtector.Unprotect(farmId));
        model.EncryptedFarmId = farmId;
        model.PscIndexID = field.PscIndexID;
        model.NVZProgrammeID = field.NVZProgrammeID;
        model.LPIDNumber = field.LPIDNumber;
        model.CropInfo1 = prevCroppings.Where(x => x.FieldID == decrptedFieldId).Select(x => x.CropInfo1).FirstOrDefault();


        model.FarmRB209CountryID = farm.RB209CountryID;
        model.FarmName = farm.Name;
        model.IsWithinNVZForFarm = farm.NVZFields == (int)NMP.Commons.Enums.NvzFields.SomeFieldsInNVZ;
        model.IsAbove300SeaLevelForFarm = farm.FieldsAbove300SeaLevel == (int)NMP.Commons.Enums.NvzFields.SomeFieldsInNVZ;

        bool isUpdateField = true;
        model.EncryptedIsUpdate = _fieldDataProtector.Protect(isUpdateField.ToString());
        if (model.SoilOverChalk != null && model.SoilTypeID != (int)NMP.Commons.Enums.SoilTypeEngland.Shallow)
        {
            model.SoilOverChalk = null;
        }
        if (model.SoilReleasingClay != null && model.SoilTypeID != (int)NMP.Commons.Enums.SoilTypeEngland.DeepClayey)
        {
            model.SoilReleasingClay = null;
            model.IsSoilReleasingClay = false;
        }
    }
    async Task<(Error error, bool? hasGrassInLastThreeYear, List<PreviousCroppingData> prevCroppings)> YearsForGrassAndArablePrevCrop(FieldViewModel model, List<Crop> cropPlans, Error error, int decrptedFieldId, List<PreviousCroppingData> prevCroppings)
    {
        bool? hasGrassInLastThreeYear = null;
        int oldestYearWithPlan = cropPlans.Any() ? cropPlans.Min(cp => cp.Year) : (model.LastHarvestYear ?? 0) + 1;// farm.LastHarvestYear to model.LastHarvestYear

        //fetch previous cropping data and extract 3 from this and assing into model.PreviousCroppingsList
        (prevCroppings, error) = await _previousCroppingLogic.FetchDataByFieldId(decrptedFieldId, oldestYearWithPlan);

        prevCroppings = prevCroppings.Where(x => x.HarvestYear < oldestYearWithPlan).ToList();
        model.PreviousCroppingsList = prevCroppings;

        //get previous grasses which harvest year is less than oldest plan.
        List<PreviousCroppingData> grassCroppings = prevCroppings.Where(x => x.HarvestYear < oldestYearWithPlan && x.CropTypeID == (int)NMP.Commons.Enums.CropTypes.Grass).ToList();
        model.PreviousGrassYears = new List<int>();
        foreach (var item in grassCroppings)
        {
            model.PreviousGrassYears.Add(item.HarvestYear ?? 0);
        }

        //update last harvest year 
        model.LastHarvestYear = oldestYearWithPlan - 1;

        if (grassCroppings.Count > 0)
        {
            //grass
            model.IsPreviousYearGrass = grassCroppings.Any(x => x.HarvestYear == model.LastHarvestYear);
            model.PreviousCroppings = grassCroppings[0];
            hasGrassInLastThreeYear = true;

        }
        else
        {
            //arable
            model.IsPreviousYearGrass = false;
            hasGrassInLastThreeYear = false;
            if (model.PreviousCroppingsList.Count > 0)
            {
                model.PreviousCroppings.HasGrassInLastThreeYear = false;
            }
            else
            {
                model.PreviousCroppings.HasGrassInLastThreeYear = null;
            }
        }

        return (error, hasGrassInLastThreeYear, prevCroppings);
    }


    static void ResetSoilOverChalkAndReleasingClay(FieldViewModel model)
    {
        if (model.SoilOverChalk != null && model.SoilTypeID != (int)NMP.Commons.Enums.SoilTypeEngland.Shallow)
        {
            model.SoilOverChalk = null;
        }

        if (model.SoilReleasingClay != null && model.SoilTypeID != (int)NMP.Commons.Enums.SoilTypeEngland.DeepClayey)
        {
            model.SoilReleasingClay = null;
            model.IsSoilReleasingClay = false;
        }
    }
    private void BindPreviousGrassesData(FieldViewModel model)
    {
        if (model.PreviousCroppingsList != null && model.PreviousGrassYears != null)
        {
            //if PreviousGrassYears does not contains last harvest year means last harvest year is arable
            PrevGrassAndCropping(model);

            // 2️. Update Arable/grass to other crop if not exist in PreviousGrassYears
            foreach (var pc in model.PreviousCroppingsList)
            {
                if (!model.PreviousGrassYears.Contains(pc.HarvestYear ?? 0) && pc.HarvestYear != model.LastHarvestYear)
                {
                    pc.Action = (int)NMP.Commons.Enums.Action.Insert;
                    pc.CropGroupID = (int)NMP.Commons.Enums.CropGroup.Other;
                    pc.CropTypeID = (int)NMP.Commons.Enums.CropTypes.Other;
                    var existing = model.PreviousCroppingsList.FirstOrDefault(pcl => pcl.HarvestYear == pc.HarvestYear);
                    if (existing != null)
                    {
                        pc.Action = (int)NMP.Commons.Enums.Action.Update;
                        existing.LayDuration = null;
                        existing.GrassManagementOptionID = null;
                        existing.HasGreaterThan30PercentClover = null;
                        existing.SoilNitrogenSupplyItemID = null;
                    }
                }
            }
        }


    }

    void PrevGrassAndCropping(FieldViewModel model)
    {
        if (!model.PreviousGrassYears.Contains(model.LastHarvestYear ?? 0))
        {
            var existing = model.PreviousCroppingsList.FirstOrDefault(pc => pc.HarvestYear == model.LastHarvestYear);
            if (existing != null)
            {
                existing.FieldID = Convert.ToInt32(_fieldDataProtector.Unprotect(model.EncryptedFieldId));
                existing.CropGroupID = model.CropGroupId;
                existing.CropTypeID = model.CropTypeID;
                existing.HasGrassInLastThreeYear = model.PreviousCroppings.HasGrassInLastThreeYear;
                existing.LayDuration = null;
                existing.GrassManagementOptionID = null;
                existing.HasGreaterThan30PercentClover = null;
                existing.SoilNitrogenSupplyItemID = null;
                existing.CropInfo1 = model.CropInfo1;
                existing.Action = existing.Action == null ? (int)NMP.Commons.Enums.Action.Update : existing.Action;
            }
            else
            {
                // Add new record if not present
                model.PreviousCroppingsList.Add(new PreviousCroppingData
                {
                    FieldID = Convert.ToInt32(_fieldDataProtector.Unprotect(model.EncryptedFieldId)),
                    CropGroupID = model.CropGroupId,
                    CropTypeID = model.CropTypeID,
                    HasGrassInLastThreeYear = model.PreviousCroppings.HasGrassInLastThreeYear,
                    HarvestYear = model.LastHarvestYear,
                    LayDuration = null,
                    GrassManagementOptionID = null,
                    HasGreaterThan30PercentClover = null,
                    SoilNitrogenSupplyItemID = null,
                    CropInfo1 = model.CropInfo1,
                    Action = (int)NMP.Commons.Enums.Action.Insert,

                });
            }
        }
        // 1️. Add or update
        foreach (var year in model.PreviousGrassYears)
        {
            var existing = model.PreviousCroppingsList.FirstOrDefault(pc => pc.HarvestYear == year);
            if (existing != null)
            {
                existing.FieldID = Convert.ToInt32(_fieldDataProtector.Unprotect(model.EncryptedFieldId));
                existing.CropGroupID = (int)NMP.Commons.Enums.CropGroup.Grass;
                existing.CropTypeID = (int)NMP.Commons.Enums.CropTypes.Grass;
                existing.HasGrassInLastThreeYear = model.PreviousCroppings.HasGrassInLastThreeYear;
                existing.LayDuration = model.PreviousCroppings.LayDuration;
                existing.GrassManagementOptionID = model.PreviousCroppings.GrassManagementOptionID;
                existing.HasGreaterThan30PercentClover = model.PreviousCroppings.HasGreaterThan30PercentClover;
                existing.SoilNitrogenSupplyItemID = model.PreviousCroppings.SoilNitrogenSupplyItemID;
                existing.Action = existing.Action == null ? (int)NMP.Commons.Enums.Action.Update : existing.Action;

            }
            else
            {
                // Add new record if not present
                model.PreviousCroppingsList.Add(new PreviousCroppingData
                {
                    FieldID = Convert.ToInt32(_fieldDataProtector.Unprotect(model.EncryptedFieldId)),
                    CropGroupID = (int)NMP.Commons.Enums.CropGroup.Grass,
                    CropTypeID = (int)NMP.Commons.Enums.CropTypes.Grass,
                    HasGrassInLastThreeYear = model.PreviousCroppings.HasGrassInLastThreeYear,
                    HarvestYear = year,
                    LayDuration = model.PreviousCroppings.LayDuration,
                    GrassManagementOptionID = model.PreviousCroppings.GrassManagementOptionID,
                    HasGreaterThan30PercentClover = model.PreviousCroppings.HasGreaterThan30PercentClover,
                    SoilNitrogenSupplyItemID = model.PreviousCroppings.SoilNitrogenSupplyItemID,
                    Action = (int)NMP.Commons.Enums.Action.Insert,

                });
            }
        }
    }
    private async Task FetchViewBegDataForUpdate(FieldViewModel model, bool? hasGrassInLastThreeYear, List<Crop> cropPlans, List<PreviousCroppingData>? prevCroppings, bool IsComingForFirstTime)
    {
        List<CommonResponse> grassManagements = await _fieldLogic.GetGrassManagementOptions();
        List<CommonResponse> soilNitrogenSupplyItems = await _fieldLogic.GetSoilNitrogenSupplyItems();
        if (IsComingForFirstTime && hasGrassInLastThreeYear.HasValue && hasGrassInLastThreeYear == true && prevCroppings != null)
        {
            ViewBag.GrassManagementOption = grassManagements?.FirstOrDefault(x => x.Id == prevCroppings
              .Where(pc => pc.CropTypeID == (int)NMP.Commons.Enums.CropTypes.Grass)
              .Select(pc => pc.GrassManagementOptionID)
              .FirstOrDefault())?.Name;

            ViewBag.SoilNitrogenSupplyItem = soilNitrogenSupplyItems?.FirstOrDefault(x => x.Id == prevCroppings
              .Where(pc => pc.CropTypeID == (int)NMP.Commons.Enums.CropTypes.Grass)
              .Select(pc => pc.SoilNitrogenSupplyItemID)
              .FirstOrDefault())?.Name;
        }
        else if (!IsComingForFirstTime)
        {
            if (model.PreviousCroppings.GrassManagementOptionID != null)
            {
                ViewBag.GrassManagementOption = grassManagements?.FirstOrDefault(x => x.Id == model.PreviousCroppings.GrassManagementOptionID)?.Name;

            }
            if (model.PreviousCroppings.SoilNitrogenSupplyItemID != null)
            {
                ViewBag.SoilNitrogenSupplyItem = soilNitrogenSupplyItems?.FirstOrDefault(x => x.Id == model.PreviousCroppings.SoilNitrogenSupplyItemID)?.Name;
            }
        }
        if (cropPlans.Any())
        {
            ViewBag.IsAnyPlan = true;
            int highestYearOfPlan = cropPlans.Max(cp => cp.Year) - 1;
            List<int> yearsToCheck = YearsToCheck(cropPlans);
            bool isEnglandAndOnlyFieldUpdate = (model.FarmRB209CountryID != (int)NMP.Commons.Enums.RB209Country.Scotland && cropPlans.Count(x => yearsToCheck.Contains(x.Year)) == 3);
            bool isScotlandAndOnlyFieldUpdate = (model.FarmRB209CountryID == (int)NMP.Commons.Enums.RB209Country.Scotland && cropPlans.Count(x => x.Year == highestYearOfPlan) == 1);
            if (isEnglandAndOnlyFieldUpdate || isScotlandAndOnlyFieldUpdate)
            {
                ViewBag.NoNeedToShowPreviousCroppingDetail = true;
            }
        }
        var previousModel = _fieldLogic.GetFieldDataBeforeUpdateFromSession(model.SessionId);

        bool isDataChanged = false;
        string action = "Action";

        if (previousModel != null)
        {
            var oldJson = JObject.FromObject(previousModel);
            var newJson = JObject.FromObject(model);

            (oldJson["PreviousCroppings"] as JObject)?
                .Property(action)?
                .Remove();

            (newJson["PreviousCroppings"] as JObject)?
                .Property(action)?
                .Remove();

            oldJson["PreviousCroppingsList"]?.Children<JObject>().Select(x => x.Property(action))
            .Where(p => p != null).ToList().ForEach(p => p.Remove());

            newJson["PreviousCroppingsList"]?.Children<JObject>().Select(x => x.Property(action))
                .Where(p => p != null).ToList().ForEach(p => p.Remove());

            isDataChanged = !JToken.DeepEquals(oldJson, newJson);
        }

        ViewBag.IsDataChange = isDataChanged;
    }


    [HttpGet]
    public IActionResult FieldRemove(Guid sessionId)
    {
        _logger.LogTrace("Field Controller : FieldRemove() action called");
        FieldViewModel? model = _fieldLogic.GetFieldDataRemoveJourneyFromSession(sessionId);
        if (model == null)
        {
            _logger.LogTrace("Field Controller : FieldRemove() action : No field data found in session.");
            return RedirectToAction(_manageFarmFieldsActionName, "Farm");
        }

        BindNMPTFarmIdAndNameForNavigation(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> FieldRemove(FieldViewModel field)
    {
        _logger.LogTrace("Field Controller : FieldRemove() post action called");
        if (field.FieldRemove == null)
        {
            ModelState.AddModelError(_fieldRemoveKey, Resource.MsgSelectAnOptionBeforeContinuing);
        }
        BindNMPTFarmIdAndNameForNavigation(field);

        if (!ModelState.IsValid)
        {
            return View(_fieldRemoveKey, field);
        }

        if (field.FieldRemove.HasValue && !field.FieldRemove.Value)
        {
            return RedirectToAction("FieldSoilAnalysisDetail", new { farmId = field.EncryptedFarmId, fieldId = field.EncryptedFieldId });
        }
        else
        {
            int fieldId = Convert.ToInt32(_fieldDataProtector.Unprotect(field.EncryptedFieldId));
            (string message, Error error) = await _fieldLogic.DeleteFieldByIdAsync(fieldId);
            if (error != null && !string.IsNullOrWhiteSpace(error.Message))
            {
                ViewBag.DeleteFieldError = error.Message;
                return View(field);
            }

            if (!string.IsNullOrWhiteSpace(message))
            {
                string isDeleted = _fieldDataProtector.Protect("true");
                string name = _fieldDataProtector.Protect(field.Name);
                _fieldLogic.RemoveFieldDataJourneySession(field.SessionId);
                return RedirectToAction(_manageFarmFieldsActionName, new { id = field.EncryptedFarmId, name = name, isDeleted = isDeleted, sessionId = Guid.NewGuid() });
            }
        }

        return View(field);
    }

    public IActionResult BackActionForCopyExistingField(string farmId, Guid sessionId)
    {
        _fieldLogic.RemoveFieldDataFromSession(sessionId);
        return RedirectToAction(_manageFarmFieldsActionName, new { id = farmId, sessionId = sessionId });
    }

    [HttpGet]
    public async Task<IActionResult> CopyExistingField(string q, Guid? sessionId)
    {
        _logger.LogTrace("Field Controller : CopyExistingField() action called");
        FieldViewModel? model = null;
        if (!sessionId.HasValue)
        {
            model = new FieldViewModel();
            sessionId = model.SessionId;
        }
        if (!string.IsNullOrEmpty(q))
        {
            model = _fieldLogic.LoadFieldDataFromSession(sessionId) ?? new FieldViewModel();
            model.FarmID = Convert.ToInt32(_farmDataProtector.Unprotect(q));
            model.EncryptedFarmId = q;
            model.SessionId = sessionId.Value;
            (FarmResponse? farm, _) = await _farmLogic.FetchFarmByIdAsync(model.FarmID);
            if (farm != null)
            {
                model.FarmName = farm.Name;
            }

            _fieldLogic.SetFieldDataToSession(model);
        }
        model = _fieldLogic.LoadFieldDataFromSession(sessionId);

        BindNMPTFarmIdAndNameForNavigation(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult CopyExistingField(FieldViewModel field)
    {
        _logger.LogTrace("Field Controller : CopyExistingField() post action called");
        if (field.CopyExistingField == null)
        {
            ModelState.AddModelError("CopyExistingField", Resource.MsgSelectAnOptionBeforeContinuing);
        }
        BindNMPTFarmIdAndNameForNavigation(field);

        if (!ModelState.IsValid)
        {
            return View(field);
        }

        _fieldLogic.SetFieldDataToSession(field);

        if (field.IsCheckAnswer)
        {
            return RedirectToAction(_checkAnswerActionName, new { sessionId = field.SessionId });
        }

        if (field.CopyExistingField != null && !(field.CopyExistingField.Value))
        {
            return RedirectToAction(_addFieldActionName, new { q = field.EncryptedFarmId, sessionId = field.SessionId });
        }

        return RedirectToAction("CopyFields", new { sessionId = field.SessionId });
    }

    [HttpGet]
    public async Task<IActionResult> CopyFields(Guid sessionId)
    {
        _logger.LogTrace("Field Controller : CopyFields() action called");
        FieldViewModel? model = _fieldLogic.LoadFieldDataFromSession(sessionId);

        if (model == null)
        {
            _logger.LogTrace("Field Controller : CopyFields() : field data not found in session");
            return RedirectToDashboard();
        }

        BindNMPTFarmIdAndNameForNavigation(model);
        (Error error, List<Field> fieldList) = await _fieldLogic.FetchFieldByFarmId(model.FarmID, Resource.lblTrue);

        if (string.IsNullOrWhiteSpace(error?.Message))
        {
            ViewBag.FieldList = fieldList;
        }

        _fieldLogic.SetFieldDataToSession(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CopyFields(FieldViewModel field)
    {
        _logger.LogTrace("Field Controller : CopyFields() post action called");

        if (field.ID == null)
        {
            ModelState.AddModelError("ID", Resource.MsgSelectAnOptionBeforeContinuing);
        }
        BindNMPTFarmIdAndNameForNavigation(field);

        if (!ModelState.IsValid)
        {
            (Error error, List<Field> fieldList) = await _fieldLogic.FetchFieldByFarmId(field.FarmID, Resource.lblTrue);
            if (string.IsNullOrWhiteSpace(error?.Message))
            {
                ViewBag.FieldList = fieldList;
            }
            return View("CopyFields", field);
        }

        _fieldLogic.SetFieldDataToSession(field);

        if (field.IsCheckAnswer)
        {
            return RedirectToAction(_checkAnswerActionName, new { sessionId = field.SessionId });
        }

        return RedirectToAction(_addFieldActionName, new { q = field.EncryptedFarmId, sessionId = field.SessionId });
    }

    [HttpGet]
    public IActionResult HasGrassInLastThreeYear(Guid sessionId)
    {
        _logger.LogTrace("Field Controller : HasGrassInLastThreeYear() action called");

        FieldViewModel? model = _fieldLogic.LoadFieldDataFromSession(sessionId);
        if (model == null)
        {
            _logger.LogTrace("Field Controller : HasGrassInLastThreeYear() : field data not found in session");
            return RedirectToDashboard();
        }
        BindNMPTFarmIdAndNameForNavigation(model);

        _fieldLogic.SetFieldDataToSession(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult HasGrassInLastThreeYear(FieldViewModel model)
    {
        _logger.LogTrace("Field Controller : HasGrassInLastThreeYear() post action called");

        if (model.PreviousCroppings.HasGrassInLastThreeYear == null)
        {
            ModelState.AddModelError(
                "PreviousCroppings.HasGrassInLastThreeYear",
                Resource.MsgSelectAnOptionBeforeContinuing);
        }
        BindNMPTFarmIdAndNameForNavigation(model);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        FieldViewModel? fieldData = _fieldLogic.LoadFieldDataFromSession(model.SessionId);

        bool hasGrassChanged = HasGrassFlagChanged(model, fieldData);
        if (!string.IsNullOrWhiteSpace(model.EncryptedIsUpdate) && hasGrassChanged)
        {
            model.IsHasGrassInLastThreeYearChange = true;
        }
        if (model.IsCheckAnswer)
        {
            IActionResult? checkAnswerResult = HandleCheckAnswer(model, hasGrassChanged, fieldData);

            if (checkAnswerResult != null)
            {
                return checkAnswerResult;
            }
        }

        _fieldLogic.SetFieldDataToSession(model);

        if (model.PreviousCroppings.HasGrassInLastThreeYear == true)
        {
            return RedirectToAction("GrassLastThreeHarvestYear", new { sessionId = model.SessionId });
        }

        ClearGrassData(model);

        if (model.IsCheckAnswer && !model.IsLastHarvestYearChange)
        {
            return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
        }

        if (hasGrassChanged)
        {
            ClearCropData(model);
            _fieldLogic.SetFieldDataToSession(model);
        }

        return RedirectToAction(_cropGroupsActionName, new { sessionId = model.SessionId });
    }

    private static bool HasGrassFlagChanged(FieldViewModel model, FieldViewModel? fieldData)
    {
        return fieldData?.PreviousCroppings != null
               && model.PreviousCroppings != null
               && fieldData.PreviousCroppings.HasGrassInLastThreeYear !=
                  model.PreviousCroppings.HasGrassInLastThreeYear;
    }

    private IActionResult? HandleCheckAnswer(
        FieldViewModel model,
        bool hasGrassChanged,
        FieldViewModel? fieldData)
    {
        if (fieldData == null)
        {
            return null;
        }

        if (!hasGrassChanged)
        {
            model.IsHasGrassInLastThreeYearChange = false;
            _fieldLogic.SetFieldDataToSession(model);

            if (!model.IsLastHarvestYearChange)
            {
                return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
            }

            return null;
        }

        model.IsHasGrassInLastThreeYearChange = true;
        _fieldLogic.SetFieldDataToSession(model);

        if (model.PreviousCroppings.HasGrassInLastThreeYear == false)
        {
            ClearCropData(model);
            ClearGrassData(model);

            _fieldLogic.SetFieldDataToSession(model);
            return RedirectToAction(_cropGroupsActionName, new { sessionId = model.SessionId });
        }

        if (model.PreviousCroppings.HasGrassInLastThreeYear == true)
        {
            _fieldLogic.SetFieldDataToSession(model);
            return RedirectToAction("GrassLastThreeHarvestYear", new { sessionId = model.SessionId });
        }

        return null;
    }

    private static void ClearGrassData(FieldViewModel model)
    {
        model.PreviousCroppings.HarvestYear = null;
        model.PreviousCroppings.GrassManagementOptionID = null;
        model.PreviousCroppings.HasGreaterThan30PercentClover = null;
        model.PreviousCroppings.SoilNitrogenSupplyItemID = null;
        model.PreviousGrassYears = null;
        model.IsPreviousYearGrass = null;
    }

    private static void ClearCropData(FieldViewModel model)
    {
        model.CropGroupId = null;
        model.CropGroup = string.Empty;
        model.CropTypeID = null;
        model.CropType = string.Empty;
    }

    private static List<int> GetLastThreeYears(int lastHarvestYear)
    {
        return new List<int>
        {
            lastHarvestYear,
            lastHarvestYear - 1,
            lastHarvestYear - 2
        };
    }

    [HttpGet]
    public async Task<IActionResult> GrassLastThreeHarvestYear(Guid sessionId)
    {
        _logger.LogTrace($"Field Controller : GrassLastThreeHarvestYear() action called");

        FieldViewModel? model = _fieldLogic.LoadFieldDataFromSession(sessionId);
        if (model == null)
        {
            _logger.LogTrace("Field Controller : field data not found in session");
            return RedirectToDashboard();
        }
        BindNMPTFarmIdAndNameForNavigation(model);
        int lastHarvestYear = model.LastHarvestYear ?? 0;
        List<int> previousYears = GetLastThreeYears(lastHarvestYear);
        if (!string.IsNullOrWhiteSpace(model.EncryptedIsUpdate))
        {
            int fieldId = Convert.ToInt32(_fieldDataProtector.Unprotect(model.EncryptedFieldId));
            List<Crop> cropPlans = await _fieldLogic.FetchCropsByFieldId(fieldId);

            if (cropPlans.Any())
            {
                int oldestYearWithPlan = cropPlans.Min(cp => cp.Year);
                previousYears = Enumerable.Range(1, 3).Select(i => oldestYearWithPlan - i).ToList();
            }
        }

        ViewBag.PreviousCroppingsYear = previousYears;
        _fieldLogic.SetFieldDataToSession(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult GrassLastThreeHarvestYear(FieldViewModel model)
    {
        _logger.LogTrace("Field Controller : GrassLastThreeHarvestYear() post action called");

        if (model.PreviousGrassYears == null)
        {
            ModelState.AddModelError("PreviousGrassYears", Resource.lblSelectAtLeastOneYearBeforeContinuing);
        }
        BindNMPTFarmIdAndNameForNavigation(model);

        int lastHarvestYear = model.LastHarvestYear ?? 0;

        if (!ModelState.IsValid)
        {
            ViewBag.PreviousCroppingsYear = GetLastThreeYears(lastHarvestYear);
            return View(model);
        }

        // Select all case
        if (model.PreviousGrassYears?.Count == 1 && model.PreviousGrassYears[0] == 0)
        {
            model.PreviousGrassYears = GetLastThreeYears(lastHarvestYear);
        }

        model.IsPreviousYearGrass = model.PreviousGrassYears?.Contains(lastHarvestYear) == true;
        BindIsGrassLastThreeHarvestYearChange(model);
        ResetCropIfPreviousYearGrassChanged(model);
        _fieldLogic.SetFieldDataToSession(model);

        if (model.PreviousGrassYears?.Count == 3)
        {
            model.PreviousCroppings.LayDuration = (int)NMP.Commons.Enums.LayDuration.ThreeYearsOrMore;
        }
        else if (model.PreviousGrassYears?.Count <= 2 && model.PreviousGrassYears[0] == model.LastHarvestYear)
        {
            model.PreviousCroppings.LayDuration = (int)NMP.Commons.Enums.LayDuration.OneToTwoYears;
        }
        else
        {
            return RedirectToAction("LayDuration", new { sessionId = model.SessionId });
        }

        _fieldLogic.SetFieldDataToSession(model);

        if (model.IsCheckAnswer && !model.IsHasGrassInLastThreeYearChange && !model.IsGrassLastThreeHarvestYearChange && !model.IsLastHarvestYearChange)
        {
            return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
        }

        return RedirectToAction("GrassManagementOptions", new { sessionId = model.SessionId });
    }

    private void BindIsGrassLastThreeHarvestYearChange(FieldViewModel model)
    {
        FieldViewModel? fieldData = _fieldLogic.LoadFieldDataFromSession(model.SessionId);
        var current = model.PreviousGrassYears ?? new List<int>();
        var previous = fieldData?.PreviousGrassYears ?? new List<int>();

        model.IsGrassLastThreeHarvestYearChange =
            !previous.ToHashSet().SetEquals(current);

    }

    private void ResetCropIfPreviousYearGrassChanged(FieldViewModel model)
    {
        FieldViewModel? fieldData = _fieldLogic.LoadFieldDataFromSession(model.SessionId);

        if (fieldData?.IsPreviousYearGrass != model.IsPreviousYearGrass &&
            model.IsPreviousYearGrass == true)
        {
            model.CropGroupId = null;
            model.CropGroup = string.Empty;
            model.CropTypeID = null;
            model.CropType = string.Empty;
        }

        _fieldLogic.SetFieldDataToSession(model);
    }


    [HttpGet]
    public async Task<IActionResult> GrassManagementOptions(Guid sessionId)
    {
        _logger.LogTrace($"Field Controller : GrassManagementOptions() action called");
        FieldViewModel? model = _fieldLogic.LoadFieldDataFromSession(sessionId);

        if (model == null)
        {
            _logger.LogTrace("Field Controller : GrassManagementOptions: field data not found in session");
            return RedirectToDashboard();
        }

        BindNMPTFarmIdAndNameForNavigation(model);
        ViewBag.GrassManagementOptions = await _fieldLogic.GetGrassManagementOptions();
        _fieldLogic.SetFieldDataToSession(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GrassManagementOptions(FieldViewModel model)
    {
        _logger.LogTrace("Field Controller : GrassManagementOptions() post action called");

        if (model.PreviousCroppings.GrassManagementOptionID == null)
        {
            ModelState.AddModelError("PreviousCroppings.GrassManagementOptionID", Resource.MsgSelectAnOptionBeforeContinuing);
        }

        BindNMPTFarmIdAndNameForNavigation(model);
        if (!ModelState.IsValid)
        {
            List<CommonResponse> commonResponses = await _fieldLogic.GetGrassManagementOptions();
            ViewBag.GrassManagementOptions = commonResponses;
            return View(model);
        }

        _fieldLogic.SetFieldDataToSession(model);

        if (model.PreviousCroppings.GrassManagementOptionID == (int)NMP.Commons.Enums.GrassManagementOption.GrazedOnly)
        {
            return RedirectToAction("HasGreaterThan30PercentClover", new { sessionId = model.SessionId });
        }

        if (model.IsCheckAnswer && (!model.IsHasGrassInLastThreeYearChange) && (!model.IsGrassLastThreeHarvestYearChange) && (!model.IsLastHarvestYearChange))
        {
            return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
        }

        if (!string.IsNullOrWhiteSpace(model.EncryptedIsUpdate) && (!model.IsGrassLastThreeHarvestYearChange) && (!model.IsHasGrassInLastThreeYearChange) && model.IsPreviousYearGrass == true)
        {
            return RedirectToAction(_updateFieldActionName, new { sessionId = model.SessionId });
        }

        return RedirectToAction("HasGreaterThan30PercentClover", new { sessionId = model.SessionId });
    }

    [HttpGet]
    public Task<IActionResult> HasGreaterThan30PercentClover(Guid sessionId)
    {
        _logger.LogTrace("Field Controller : HasGreaterThan30PercentClover() action called");

        FieldViewModel? model = _fieldLogic.LoadFieldDataFromSession(sessionId);
        if (model == null)
        {
            _logger.LogTrace("Field Controller : HasGreaterThan30PercentClover(): field data not found in session");
            return Task.FromResult(RedirectToDashboard());
        }

        BindNMPTFarmIdAndNameForNavigation(model);
        _fieldLogic.SetFieldDataToSession(model);
        return Task.FromResult<IActionResult>(View(model));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult HasGreaterThan30PercentClover(FieldViewModel model)
    {
        _logger.LogTrace("Field Controller : HasGreaterThan30PercentClover() post action called");

        if (model.PreviousCroppings.HasGreaterThan30PercentClover == null)
        {
            ModelState.AddModelError("PreviousCroppings.HasGreaterThan30PercentClover", Resource.MsgSelectAnOptionBeforeContinuing);
        }

        BindNMPTFarmIdAndNameForNavigation(model);
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        _fieldLogic.SetFieldDataToSession(model);

        if (model.IsCheckAnswer && (!model.IsHasGrassInLastThreeYearChange) && (!model.IsGrassLastThreeHarvestYearChange) && (!model.IsLastHarvestYearChange))
        {
            return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
        }

        if (model.PreviousCroppings.HasGreaterThan30PercentClover.HasValue && model.PreviousCroppings.HasGreaterThan30PercentClover.Value)
        {
            model.PreviousCroppings.SoilNitrogenSupplyItemID = null;
            _fieldLogic.SetFieldDataToSession(model);
            if (model.IsPreviousYearGrass == false)
            {
                return RedirectToAction(_cropGroupsActionName, new { sessionId = model.SessionId });
            }

            if (!string.IsNullOrWhiteSpace(model.EncryptedIsUpdate))
            {
                return RedirectToAction(_updateFieldActionName, new { sessionId = model.SessionId });
            }

            return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
        }
        else
        {
            return RedirectToAction("SoilNitrogenSupplyItems", new { sessionId = model.SessionId });
        }
    }

    [HttpGet]
    public async Task<IActionResult> SoilNitrogenSupplyItems(Guid sessionId)
    {
        _logger.LogTrace("Field Controller : SoilNitrogenSupplyItems() action called");
        FieldViewModel? model = _fieldLogic.LoadFieldDataFromSession(sessionId);

        if (model == null)
        {
            _logger.LogTrace("Field Controller : SoilNitrogenSupplyItems() : field data not found in session");
            return RedirectToDashboard();
        }

        BindNMPTFarmIdAndNameForNavigation(model);
        List<CommonResponse> commonResponses = await _fieldLogic.GetSoilNitrogenSupplyItems();
        ViewBag.SoilNitrogenSupplyItems = commonResponses.OrderBy(x => x.Id);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SoilNitrogenSupplyItems(FieldViewModel model)
    {
        _logger.LogTrace("Field Controller : SoilNitrogenSupplyItems() post action called");

        if (model.PreviousCroppings.SoilNitrogenSupplyItemID == null)
        {
            ModelState.AddModelError("PreviousCroppings.SoilNitrogenSupplyItemID", Resource.MsgSelectAnOptionBeforeContinuing);
        }
        BindNMPTFarmIdAndNameForNavigation(model);

        if (!ModelState.IsValid)
        {
            List<CommonResponse> commonResponses = await _fieldLogic.GetSoilNitrogenSupplyItems();
            ViewBag.SoilNitrogenSupplyItems = commonResponses.OrderBy(x => x.Id);
            return View(model);
        }

        _fieldLogic.SetFieldDataToSession(model);

        if (model.IsCheckAnswer && (!model.IsHasGrassInLastThreeYearChange) && (!model.IsLastHarvestYearChange))
        {
            return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
        }

        if (model.IsPreviousYearGrass == false && model.CropGroupId == null)
        {
            return RedirectToAction(_cropGroupsActionName, new { sessionId = model.SessionId });
        }

        if (!string.IsNullOrWhiteSpace(model.EncryptedIsUpdate))
        {
            return RedirectToAction(_updateFieldActionName, new { sessionId = model.SessionId });
        }

        return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
    }

    [HttpGet]
    public async Task<IActionResult> LayDuration(Guid sessionId)
    {
        _logger.LogTrace("Field Controller : LayDuration() action called");
        FieldViewModel? model = _fieldLogic.LoadFieldDataFromSession(sessionId);

        if (model == null)
        {
            _logger.LogTrace("Field Controller : LayDuration() : field data not found in session");
            return RedirectToDashboard();
        }

        BindNMPTFarmIdAndNameForNavigation(model);
        _fieldLogic.SetFieldDataToSession(model);
        return await Task.FromResult(View(model));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> LayDuration(FieldViewModel model)
    {
        _logger.LogTrace("Field Controller : LayDuration() post action called");

        if (model.PreviousCroppings.LayDuration == null)
        {
            ModelState.AddModelError("PreviousCroppings.LayDuration", Resource.MsgSelectAnOptionBeforeContinuing);
        }

        BindNMPTFarmIdAndNameForNavigation(model);
        if (!ModelState.IsValid)
        {
            return Task.FromResult<IActionResult>(View(model));
        }

        _fieldLogic.SetFieldDataToSession(model);

        if (model.IsCheckAnswer && (!model.IsHasGrassInLastThreeYearChange) && (!model.IsLastHarvestYearChange) && (!model.IsGrassLastThreeHarvestYearChange))
        {
            return Task.FromResult<IActionResult>(RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId }));
        }

        if (!string.IsNullOrWhiteSpace(model.EncryptedIsUpdate) && (!model.IsHasGrassInLastThreeYearChange) && model.IsPreviousYearGrass == true && (!model.IsGrassLastThreeHarvestYearChange))
        {
            return Task.FromResult<IActionResult>(RedirectToAction(_updateFieldActionName, new { sessionId = model.SessionId }));
        }

        return Task.FromResult<IActionResult>(RedirectToAction("GrassManagementOptions", new { sessionId = model.SessionId }));
    }

    [HttpGet]
    public IActionResult Cancel(Guid sessionId)
    {
        _logger.LogTrace("Field Controller : Cancel() action called");
        FieldViewModel? model = _fieldLogic.LoadFieldDataFromSession(sessionId);
        try
        {
            if (model == null)
            {
                _logger.LogTrace("Field Controller : field data not found in session");
                return RedirectToDashboard();
            }
            else
            {
                BindNMPTFarmIdAndNameForNavigation(model);
            }
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Field Controller : Exception in Cancel() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData[_addFieldErrorTempData] = ex.Message;
            return RedirectToAction(_checkAnswerActionName, new { sessionId = sessionId });
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Cancel(FieldViewModel model)
    {
        _logger.LogTrace("Field Controller : Cancel() post action called");

        if (model.IsCancel == null)
        {
            ModelState.AddModelError("IsCancel", Resource.MsgSelectAnOptionBeforeContinuing);
        }

        BindNMPTFarmIdAndNameForNavigation(model);
        if (!ModelState.IsValid)
        {
            return View("Cancel", model);
        }

        if (model.IsCancel.HasValue && !model.IsCancel.Value)
        {
            if (string.IsNullOrWhiteSpace(model.EncryptedFieldId))
            {
                return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
            }
            else
            {
                return RedirectToAction(_updateFieldActionName, new { sessionId = model.SessionId });
            }
        }
        else
        {
            string isComingFromUpdate = !string.IsNullOrWhiteSpace(model.EncryptedIsUpdate) ? _fieldDataProtector.Protect(true.ToString()) : _fieldDataProtector.Protect(false.ToString());
            return RedirectToAction("CreateFieldCancel", new { id = model.EncryptedFarmId, q = isComingFromUpdate, sessionId = model.SessionId });
        }
    }

    [HttpGet]
    public IActionResult LastHarvestYear(Guid sessionId)
    {
        _logger.LogTrace("Field Controller : LastHarvestYear() action called");
        FieldViewModel? model = _fieldLogic.LoadFieldDataFromSession(sessionId);

        if (model == null)
        {
            _logger.LogTrace("Field Controller : LastHarvestYear() : field data not found in session");
            return RedirectToDashboard();
        }

        BindNMPTFarmIdAndNameForNavigation(model);
        SetLastHarvestYearViewBag();
        return View(model);

    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult LastHarvestYear(FieldViewModel model)
    {
        _logger.LogTrace("Field Controller : LastHarvestYear() post action called");
        if (model.LastHarvestYear == null)
        {
            ModelState.AddModelError("LastHarvestYear", Resource.MsgSelectAHarvestYearBeforeContinuing);
        }

        BindNMPTFarmIdAndNameForNavigation(model);
        if (!ModelState.IsValid)
        {
            SetLastHarvestYearViewBag();
            return View(_lastHarvestYearActionName, model);
        }

        FieldViewModel? fieldViewModel = _fieldLogic.LoadFieldDataFromSession(model.SessionId);

        if (fieldViewModel != null && fieldViewModel.LastHarvestYear != model.LastHarvestYear)
        {
            model.IsLastHarvestYearChange = true;
        }

        _fieldLogic.SetFieldDataToSession(model);
        if (model.FarmRB209CountryID != (int)NMP.Commons.Enums.RB209Country.Scotland)
        {
            return RedirectToAction("HasGrassInLastThreeYear", new { sessionId = model.SessionId });
        }
        else
        {
            model.PreviousCroppings.HasGrassInLastThreeYear = false;
            _fieldLogic.SetFieldDataToSession(model);
            return RedirectToAction("CropGroups", new { sessionId = model.SessionId });
        }
    }

    private void SetLastHarvestYearViewBag()
    {
        DateTime currentDate = System.DateTime.Now;
        DateTime startOfCurrentHarvestYear = new DateTime(currentDate.Year, 4, 1, 00, 00, 00, DateTimeKind.Unspecified);
        DateTime endOfCurrentHarvestYear = new DateTime(currentDate.Year + 1, 3, 31, 00, 00, 00, DateTimeKind.Unspecified);
        int secondLastHarvestYear = System.DateTime.Now.Year - 1;
        int lastHarvestYear = System.DateTime.Now.Year;

        if (currentDate.Date >= startOfCurrentHarvestYear.Date && currentDate.Date <= endOfCurrentHarvestYear.Date) // Between April and February
        {
            secondLastHarvestYear = currentDate.Year - 1;
            lastHarvestYear = currentDate.Year;
        }
        else if (currentDate.Date < startOfCurrentHarvestYear.Date)
        {
            secondLastHarvestYear = currentDate.Year - 2;
            lastHarvestYear = currentDate.Year - 1;
        }
        else if (currentDate.Date > endOfCurrentHarvestYear.Date)
        {
            secondLastHarvestYear = currentDate.Year;
            lastHarvestYear = currentDate.Year + 1;
        }
        ViewBag.LastHarvestYear = lastHarvestYear;
        ViewBag.SecondLastHarvestYear = secondLastHarvestYear;
    }





    [HttpGet]
    public IActionResult LPIDNumber(Guid sessionId)
    {
        _logger.LogTrace("Field Controller : LPIDNumber() action called");
        FieldViewModel? model = _fieldLogic.LoadFieldDataFromSession(sessionId);

        if (model == null)
        {
            _logger.LogTrace("Field Controller : LPIDNumber() action : Field data is not available in session");
            return RedirectToDashboard();
        }
        BindNMPTFarmIdAndNameForNavigation(model);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult LPIDNumber(FieldViewModel model)
    {
        _logger.LogTrace("Field Controller : LPIDNumber() post action called");

        BindNMPTFarmIdAndNameForNavigation(model);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        _fieldLogic.SetFieldDataToSession(model);

        if (model.IsCheckAnswer)
        {
            return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
        }

        if (!string.IsNullOrWhiteSpace(model.EncryptedIsUpdate))
        {
            return RedirectToAction(_updateFieldActionName, new { sessionId = model.SessionId });
        }

        return RedirectToAction("FieldMeasurements", new { sessionId = model.SessionId });
    }

    [HttpGet]
    public async Task<IActionResult> NitrateVulnerableZones(Guid sessionId)
    {
        _logger.LogTrace("Field Controller : NitrateVulnerableZones() action called");
        FieldViewModel? model = _fieldLogic.LoadFieldDataFromSession(sessionId);

        if (model == null)
        {
            _logger.LogTrace("Field Controller : NitrateVulnerableZones() action : Field data is not available in session");
            return RedirectToDashboard();
        }
        BindNMPTFarmIdAndNameForNavigation(model);
        await BindNitrateVulnerableZones(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> NitrateVulnerableZones(FieldViewModel model)
    {
        _logger.LogTrace("Field Controller : NitrateVulnerableZones() post action called");
        if (model.NVZProgrammeID == null)
        {
            ModelState.AddModelError("NVZProgrammeID", Resource.MsgSelectAnOptionBeforeContinuing);
        }
        BindNMPTFarmIdAndNameForNavigation(model);

        if (!ModelState.IsValid)
        {
            await BindNitrateVulnerableZones(model);
            return View(model);
        }
        model.IsNVZProgrammeNeedToShow = true;
        _fieldLogic.SetFieldDataToSession(model);

        if (model.IsCheckAnswer)
        {
            return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
        }

        if (!string.IsNullOrWhiteSpace(model.EncryptedIsUpdate))
        {
            return RedirectToAction(_updateFieldActionName, new { sessionId = model.SessionId });
        }
        return RedirectToAction(_elevationFieldActionName, new { sessionId = model.SessionId });
    }

    private async Task FetchPscIndexList()
    {
        List<CommonResponse> pscIndexList = await _fieldLogic.FetchPscIndex();
        ViewBag.PscIndexList = pscIndexList;
    }
    [HttpGet]
    public async Task<IActionResult> PscIndex(Guid sessionId)
    {
        _logger.LogTrace("Field Controller : PscIndex() action called");
        FieldViewModel? model = _fieldLogic.LoadFieldDataFromSession(sessionId);

        if (model == null)
        {
            _logger.LogTrace("Field Controller : PscIndex() action : Field data is not available in session");
            return RedirectToDashboard();
        }
        BindNMPTFarmIdAndNameForNavigation(model);
        await FetchPscIndexList();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PscIndex(FieldViewModel model)
    {
        _logger.LogTrace("Field Controller : PscIndex() post action called");
        if (model.PscIndexID == null)
        {
            ModelState.AddModelError("PscIndexID", Resource.MsgSelectAnOptionBeforeContinuing);
        }
        BindNMPTFarmIdAndNameForNavigation(model);

        if (!ModelState.IsValid)
        {
            await FetchPscIndexList();
            return View(model);
        }

        _fieldLogic.SetFieldDataToSession(model);

        if (model.IsCheckAnswer)
        {
            return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
        }

        if (!string.IsNullOrWhiteSpace(model.EncryptedIsUpdate))
        {
            return RedirectToAction(_updateFieldActionName, new { sessionId = model.SessionId });
        }
        return RedirectToAction(_recentSoilAnalysisQuestion, new { sessionId = model.SessionId });
    }

    private async Task SoilAnalysisViewModel(FieldViewModel model)
    {
        var (nutrients, error) = await _fieldLogic.FetchNutrientsAsync();
        if (nutrients != null)
        {
            var nutrientId = nutrients.FirstOrDefault(n => n.nutrient.Equals(Resource.lblPhosphate))?.nutrientId ?? 0;
            (List<SoilMethologiesResponse>? soilMethologiesList, Error? _) = await _soilService.FetchSoilMethodologies(nutrientId, model.FarmRB209CountryID.Value);
            if (error == null && soilMethologiesList != null && soilMethologiesList.Count > 0)
            {
                var selectListItems = soilMethologiesList.OrderBy(x => x.methodology).Select(f => new SelectListItem
                {
                    Value = f.methodologyId.ToString(),
                    Text = f.methodology
                }).ToList();
                ViewBag.SoilMethologiesList = selectListItems;

            }
        }
    }
    [HttpGet]
    public async Task<IActionResult> SoilAnalysesMethod(Guid sessionId)
    {
        _logger.LogTrace($"Field Controller: SoilAnalysesMethod() action called.");
        FieldViewModel? model = _fieldLogic.LoadFieldDataFromSession(sessionId);
        if (model == null)
        {
            _logger.LogTrace("SoilAnalysisController: Session expired in SoilAnalysesMethod() action.");
            return RedirectToDashboard();
        }
        BindNMPTFarmIdAndNameForNavigation(model);
        await SoilAnalysisViewModel(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SoilAnalysesMethod(FieldViewModel model)
    {
        _logger.LogTrace($"Field Controller: SoilAnalysesMethod() post action called.");

        if (model.SoilAnalyses.PhosphorusMethodologyID == null)
        {
            ModelState.AddModelError("SoilAnalyses.PhosphorusMethodologyID", Resource.MsgSelectAnOptionBeforeContinuing);
        }

        BindNMPTFarmIdAndNameForNavigation(model);
        if (!ModelState.IsValid)
        {
            await SoilAnalysisViewModel(model);
            return await Task.FromResult(View(model));
        }
        if (model.IsCheckAnswer)
        {
            FieldViewModel? fieldViewModel = _fieldLogic.LoadFieldDataFromSession(model.SessionId);
            if (fieldViewModel != null && fieldViewModel.SoilAnalyses != null && fieldViewModel.SoilAnalyses.PhosphorusMethodologyID == model.SoilAnalyses.PhosphorusMethodologyID)
            {
                model.SoilAnalyses.IsSoilAnalysesMethodChange = false;
                _fieldLogic.SetFieldDataToSession(model);
                return await Task.FromResult(RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId }));
            }
            else
            {
                model.SoilAnalyses.IsSoilAnalysesMethodChange = true;
                model.SoilAnalyses.SoilNutrientValueTypeName = null;
                ClearNutrientValues(model);
                model.SoilAnalyses.SoilNutrientValueType = null;
            }
        }
        _fieldLogic.SetFieldDataToSession(model);

        return await Task.FromResult(RedirectToAction("SoilNutrientValueType", new { sessionId = model.SessionId }));

    }

    public IActionResult RedirectForFieldRemove(string? q, string? r, string? s, string? t)
    {
        FieldViewModel model = new FieldViewModel();
        if (!string.IsNullOrWhiteSpace(r))
        {
            model.EncryptedFieldId = r;
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            model.EncryptedFarmId = q;
        }
        if (!string.IsNullOrWhiteSpace(s))
        {
            model.Name = _fieldDataProtector.Unprotect(s);
        }
        if (!string.IsNullOrWhiteSpace(t))
        {
            model.FarmName = _farmDataProtector.Unprotect(t);
        }
        _fieldLogic.SetFieldDataRemoveJourneyToSession(model);
        _logger.LogTrace("Field Controller : RedirectForFieldRemove() action called");
        return RedirectToAction(_fieldRemoveKey, _fieldKey, new { sessionId = model.SessionId });
    }

}