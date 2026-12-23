using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Build.Execution;
using Microsoft.CodeAnalysis.Elfie.Diagnostics;
using Microsoft.CodeAnalysis.Elfie.Extensions;
using Newtonsoft.Json;
using NMP.Application;
using NMP.Commons.Enums;
using NMP.Commons.Helpers;
using NMP.Commons.Models;
using NMP.Commons.Resources;
using NMP.Commons.ServiceResponses;
using NMP.Commons.ViewModels;
using NMP.Portal.Helpers;
using Parlot.Fluent;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using System.Net;
using static Microsoft.ApplicationInsights.MetricDimensionNames.TelemetryContext;
using static System.Runtime.InteropServices.JavaScript.JSType;
using Error = NMP.Commons.ServiceResponses.Error;

namespace NMP.Portal.Controllers;

[Authorize]
public class CropController(ILogger<CropController> logger, IDataProtectionProvider dataProtectionProvider,
     IFarmLogic farmLogic, IFieldLogic fieldLogic, ICropLogic cropLogic,
     IPreviousCroppingLogic previousCroppingLogic, IMannerLogic mannerLogic) : Controller
{
    private readonly ILogger<CropController> _logger = logger;
    private readonly IDataProtector _farmDataProtector = dataProtectionProvider.CreateProtector("NMP.Portal.Controllers.FarmController");
    private readonly IDataProtector _fieldDataProtector = dataProtectionProvider.CreateProtector("NMP.Portal.Controllers.FieldController");
    private readonly IDataProtector _cropDataProtector = dataProtectionProvider.CreateProtector("NMP.Portal.Controllers.CropController");
    private readonly IFarmLogic _farmLogic = farmLogic;
    private readonly IFieldLogic _fieldLogic = fieldLogic;
    private readonly ICropLogic _cropLogic = cropLogic;
    private readonly IPreviousCroppingLogic _previousCroppingLogic = previousCroppingLogic;
    private readonly IMannerLogic _mannerLogic = mannerLogic;
    private const string _cropInfoTwoActionName = "CropInfoTwo";
    private const string _cropDataSessionKey = "CropData";
    private const string _plansAndRecordsOverviewActionName = "PlansAndRecordsOverview";
    private const string _cropGroupsActionName = "CropGroups";
    private const string _farmSummaryActionName = "FarmSummary";
    private const string _harvestYearOverviewActionName = "HarvestYearOverview";
    private const string _tempDataErrorKey = "Error";
    private const string _checkAnswerActionName = "CheckAnswer";
    private const string _harvestYearForPlanActionName = "HarvestYearForPlan";
    private const string _cropDataBeforeUpdateSessionKey = "CropDataBeforeUpdate";
    private const string _defoliationActionName = "Defoliation";
    private const string _excessWinterRainfallActionName = "ExcessWinterRainfall";
    private const string _cropTypeTempErrorName = "CropTypeError";
    private const string _cropPrefix = "Crops[";
    private const string _yieldPrefix = "].Yield";
    private const string _grassGrowthClassActionName = "GrassClass";
    private const string _copyCheckAnswerActionName = "CopyCheckAnswer";
    private const string _cropGroupName = "CropGroupName";
    private const string _cropFields = "CropFields";
    private const string _cropTypes = "CropTypes";
    private const string _sowingDateQuestion = "SowingDateQuestion";
    private const string _errorOnSelectField = "ErrorOnSelectField";
    private const string _swardType = "SwardType";
    private const string _yieldQuestion = "YieldQuestion";
    private const string _sowingDate = "SowingDate";
    private const string _sowingDateError = "SowingDateError";
    private const string _cropInfoOne = "CropInfoOne";
    private const string _yield = "Yield";
    private const string _errorCreatePlan = "ErrorCreatePlan";
    private const string _errorOnHarvestYearOverview = "ErrorOnHarvestYearOverview";
    private const string _recommendationsActionName = "Recommendations";
    private const string _defoliationSequenceActionName = "DefoliationSequence";  //_twoParamStringFormat
    private const string _harvestYearPlanActionName = "HarvestYearPlan";
    private const string _organicManureKey = "OrganicManure";
    private const string _fertiliserManureKey = "FertiliserManure";
    private const string _fertiliserDataBeforeUpdateKey = "FertiliserManureBeforeUpdate";
    private const string _organicDataBeforeUpdateKey = "OrganicDataBeforeUpdate";
    private const string _currentSwardActionName = "CurrentSward";
    private const string _twoParamStringFormat = "{0} {1}";  //DefoliationError
    private const string _grassSeasonModelProp = "GrassSeason";
    private const string _defoliationError = "DefoliationError";  //GrassGrowthClassError
    private const string _grassGrowthClassError = "GrassGrowthClassError";
    private const string _freshWeightYieldsManual = "FreshWeightYieldsManual";
    private const string _freshWeightYieldsDefault = "FreshWeightYieldsDefault";
    private const string _previousGrassManagement = "PreviousGrassManagement";
    private const string _isPermanentSward = "IsPermanentSward";
    private const string _dryMatterYieldActionName = "DryMatterYield";
    private const string _previousCroppingSessionKey = "PreviousCroppingData";
    private const string _cropGroupErrorKey = "CropGroupError";

    private void BindNMPTFarmIdAndNameForNavigation(PlanViewModel? model)
    {
        ViewBag.NMPTFarmId = model?.EncryptedFarmId;
        ViewBag.NMPTFarmName = model?.FarmName;
        ViewBag.Year = model?.EncryptedHarvestYear;
        ViewBag.SessionId = model?.SessionId;
    }

    public async Task<IActionResult> Index()
    {
        _logger.LogTrace("Crop Controller : Index() action called");
        return await Task.FromResult(View());
    }

    public async Task<IActionResult> CreateCropPlanCancel(string q, Guid? sessionId)
    {
        _logger.LogTrace("Crop Controller : CreateCropPlanCancel({Q}) action called", q);
        _cropLogic.RemoveCropSession(sessionId);

        if (!string.IsNullOrWhiteSpace(q))
        {
            int farmId = Convert.ToInt32(_farmDataProtector.Unprotect(q));
            List<PlanSummaryResponse> planSummaryResponse = await _cropLogic.FetchPlanSummaryByFarmId(farmId, 0);

            if (planSummaryResponse.Count > 0)
            {
                return await Task.FromResult(RedirectToAction(_plansAndRecordsOverviewActionName, "Crop", new { id = q, sessionId = sessionId }));
            }
        }
        return await Task.FromResult(RedirectToAction(_farmSummaryActionName, "Farm", new { Id = q, sessionId = sessionId }));
    }



    [HttpGet]
    [SuppressMessage("SonarAnalyzer.CSharp", "S6967:ModelState.IsValid should be called in controller actions", Justification = "No validation is needed as data is not saving in database.")]
    public async Task<IActionResult> HarvestYearForPlan(string q, string? year, bool? isPlanRecord, Guid? sessionId)
    {
        _logger.LogTrace("Crop Controller : HarvestYearForPlan({Q}, {Year}, {IsPlanRecord}) action called", q, year, isPlanRecord);

        if (IsMissingParameters(q, year))
        {
            return HandleBadRequest();
        }

        var model = _cropLogic.GetCropFromSession(sessionId) ?? new PlanViewModel();

        try
        {
            if (!string.IsNullOrWhiteSpace(q))
            {
                await InitializeFarmContextAsync(model, q);
                BindNMPTFarmIdAndNameForNavigation(model);
                if (!string.IsNullOrWhiteSpace(year))
                {
                    return HandleHarvestYearSelection(model, year, isPlanRecord);
                }

                _cropLogic.SetCropToSession(model);
            }

            return await ResolveNavigationAsync(model);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Crop Controller: Exception in HarvestYearForPlan() action : {Message} {StackTrace}", ex.Message, ex.StackTrace);
            TempData[_tempDataErrorKey] = ex.Message;
            return RedirectToAction(_farmSummaryActionName, "Farm", new { id = q, sessionId = sessionId });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult HarvestYearForPlan(PlanViewModel model)
    {
        _logger.LogTrace("Crop Controller : HarvestYearForPlan() action posted");

        if (!model.Year.HasValue)
        {
            ModelState.AddModelError("Year", string.Format(Resource.MsgSelectANameOfFieldBeforeContinuing, Resource.lblYear.ToLower()));
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        _cropLogic.SetCropToSession(model);

        if (model.IsCheckAnswer)
        {
            for (int i = 0; i < model.Crops?.Count; i++)
            {
                model.Crops[i].Year = model.Year ?? 0;
            }

            _cropLogic.SetCropToSession(model);

            return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
        }

        return RedirectToAction(_cropGroupsActionName, new { sessionId = model.SessionId });
    }

    private IActionResult HandleHarvestYearSelection(
    PlanViewModel model,
    string encryptedYear,
    bool? isPlanRecord)
    {
        model.Year = Convert.ToInt32(_farmDataProtector.Unprotect(encryptedYear));

        model.IsAddAnotherCrop = isPlanRecord != true;
        model.IsPlanRecord = isPlanRecord == true;

        _cropLogic.SetCropToSession(model);
        return RedirectToAction(_cropGroupsActionName, new { sessionId = model.SessionId });
    }

    private async Task<IActionResult> ResolveNavigationAsync(PlanViewModel model)
    {
        var plans = await _cropLogic.FetchPlanSummaryByFarmId(Convert.ToInt32(_farmDataProtector.Unprotect(model.EncryptedFarmId)), 0);

        if (!plans.Any() && model.IsPlanRecord != true)
        {
            return RedirectToAction(_farmSummaryActionName, "Farm", new { id = model.EncryptedFarmId, sessionId = model.SessionId });
        }

        if (model.IsPlanRecord == true)
        {
            return RedirectToAction(_plansAndRecordsOverviewActionName, "Crop",
                new
                {
                    id = model.EncryptedFarmId,
                    year = _farmDataProtector.Protect(plaintext: model.Year.ToString()),
                    sessionId = model.SessionId
                });
        }

        if (model.IsAddAnotherCrop)
        {
            return RedirectToAction(_harvestYearOverviewActionName, "Crop",
                new
                {
                    id = model.EncryptedFarmId,
                    year = _farmDataProtector.Protect(model.Year.ToString()),
                    sessionId = model.SessionId
                });
        }

        return View("HarvestYearForPlan", model);
    }

    private async Task InitializeFarmContextAsync(PlanViewModel model, string encryptedFarmId)
    {
        int farmId = Convert.ToInt32(_farmDataProtector.Unprotect(encryptedFarmId));
        model.EncryptedFarmId = encryptedFarmId;

        var (farm, _) = await _farmLogic.FetchFarmByIdAsync(farmId);
        model.FarmRB209CountryID = farm?.RB209CountryID;
        model.FarmName = farm?.Name;
    }

    private IActionResult HandleBadRequest()
    {
        _logger.LogError("Crop Controller : Parameter missing in HarvestYearForPlan() action");
        return Functions.RedirectToErrorHandler((int)HttpStatusCode.BadRequest);
    }

    private static bool IsMissingParameters(string q, string? year)
    => string.IsNullOrWhiteSpace(q) && string.IsNullOrWhiteSpace(year);
    public IActionResult RedirectToDashboard()
    {
        return RedirectToAction("Index", "Dashboard", new { area = "" });
    }

    [HttpGet]
    public async Task<IActionResult> CropGroups(Guid? sessionId)
    {
        _logger.LogTrace("Crop Controller : CropGroups() action called");
        PlanViewModel? model = _cropLogic.GetCropFromSession(sessionId);
        try
        {
            if (model == null)
            {
                _logger.LogError("Crop Controller : Session not found in HarvestYearForPlan() action");
                return RedirectToDashboard();
            }

            (FarmResponse? farm, _) = await _farmLogic.FetchFarmByIdAsync(Convert.ToInt32(_farmDataProtector.Unprotect(model.EncryptedFarmId)));
            model.FarmRB209CountryID = farm?.RB209CountryID;
            model.CountryId = farm?.CountryID;
            model.FarmName = farm?.Name;
            model.FarmID = farm?.ID;
            BindNMPTFarmIdAndNameForNavigation(model);
            if (model.FarmRB209CountryID.HasValue)
            {
                ViewBag.CropGroupList =
                    await GetCropGroups(model.FarmRB209CountryID.Value);
            }

            if (model.IsCropGroupChange)
            {
                model.IsCropGroupChange = false;
                _cropLogic.SetCropToSession(model);
            }
            _cropLogic.RemoveHarvestYearFromSession(model.FarmID ?? 0, model.Year ?? 0);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Crop Controller: Exception in CropGroups() action : {Message} {StackTrace}", ex.Message, ex.StackTrace);
            TempData["ErrorOnHarvestYear"] = ex.Message;
            return RedirectToAction(_harvestYearForPlanActionName, new { sessionId = sessionId });
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CropGroups(PlanViewModel model)
    {
        _logger.LogTrace("Crop Controller : CropGroups() action posted");
        try
        {
            if (model.CropGroupId == null)
            {
                ModelState.AddModelError("CropGroupId", string.Format(Resource.MsgSelectANameOfFieldBeforeContinuing, Resource.lblCropGroup.ToLower()));
            }
            BindNMPTFarmIdAndNameForNavigation(model);
            if (!ModelState.IsValid)
            {
                ViewBag.EncryptedHarvestYear = _farmDataProtector.Protect(model.Year.ToString());
                if (model.FarmRB209CountryID.HasValue)
                {
                    ViewBag.CropGroupList =
                        await GetCropGroups(model.FarmRB209CountryID.Value);
                }
                return View(model);
            }

            PlanViewModel? CropData = _cropLogic.GetCropFromSession(model.SessionId);

            if (CropData == null)
            {
                _logger.LogError("Crop Controller : Session not found in CropGroups() post action");
                return RedirectToDashboard();
            }
            else
            {
                if (CropData.CropGroupId != model.CropGroupId)
                {
                    model.CropType = string.Empty;
                    model.CropTypeID = null;
                    model.CropInfo1 = null;
                    model.CropInfo2 = null;
                    model.CropInfo1Name = null;
                    model.CropInfo2Name = null;
                    model.IsCropGroupChange = true;
                    _cropLogic.SetCropToSession(model);
                }
                else if ((CropData.CropGroupId == (int)NMP.Commons.Enums.CropGroup.Grass ||
                            CropData.CropGroupId == (int)NMP.Commons.Enums.CropGroup.Other)
                            && model.IsCheckAnswer && (!model.IsCropGroupChange))
                {
                    return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
                }
            }

            if (model.CropGroupId == (int)NMP.Commons.Enums.CropGroup.Other)
            {
                model.CropInfo1 = null;
                model.CropInfo2 = null;
                model.CropInfo1Name = null;
                model.CropInfo2Name = null;
            }
            else
            {
                model.OtherCropName = null;
            }

            if (model.CropGroupId != null)
            {
                model.CropGroup = await _fieldLogic.FetchCropGroupById(model.CropGroupId.Value);
            }


            _cropLogic.SetCropToSession(model);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Crop Controller: Exception in CropGroups() post action : {Message} : {StackTrace}", ex.Message, ex.StackTrace);
            TempData[_cropGroupErrorKey] = ex.Message;
            return View(model);
        }

        return await BindPropertiesForGrass(model);
    }

    private async Task<List<CropGroupResponse>> GetCropGroups(int farmRB209CountryID)
    {
        List<CropGroupResponse> cropGroups = await _fieldLogic.FetchCropGroups();
        var cropGroupsList = cropGroups.Where(x => x.CountryId == farmRB209CountryID || x.CountryId == (int)NMP.Commons.Enums.RB209Country.All).ToList();
        return cropGroupsList.OrderBy(c => c.CropGroupName).ToList();
    }

    private async Task<PlanViewModel> BindCropTypeId(PlanViewModel model)
    {
        if (model.CropGroupId == (int)NMP.Commons.Enums.CropGroup.Other || model.CropGroupId == (int)NMP.Commons.Enums.CropGroup.Grass)
        {
            model.CropTypeID = await _cropLogic.FetchCropTypeByGroupId(model.CropGroupId ?? 0);
        }
        return model;
    }

    private async Task<IActionResult> BindPropertiesForGrass(PlanViewModel model)
    {
        if (model.CropGroupId != (int)NMP.Commons.Enums.CropGroup.Grass && model.CropTypeID.HasValue)
        {
            model.CropType = await _fieldLogic.FetchCropTypeById(model.CropTypeID.Value);
        }
        if (model.CropGroupId == (int)NMP.Commons.Enums.CropGroup.Grass)
        {
            model.CropType = Resource.lblGrass;
            model = await BindCropTypeId(model);

            //Fetch fields allowed for second crop based on first crop
            if (string.IsNullOrWhiteSpace(model.EncryptedIsCropUpdate))
            {
                int farmID = Convert.ToInt32(_farmDataProtector.Unprotect(model.EncryptedFarmId));
                List<Field> fieldList = await _fieldLogic.FetchFieldsByFarmId(farmID);
                List<SelectListItem> selectListItem = fieldList.Select(f => new SelectListItem
                {
                    Value = f.ID.ToString(),
                    Text = f.Name
                }).ToList();


                (List<HarvestYearPlanResponse> harvestYearPlanResponse, _) = await _cropLogic.FetchHarvestYearPlansByFarmId(model.Year ?? 0, farmID);

                (model, selectListItem, List<int> fieldsAllowedForSecondCrop) = await BindCropOrder(model, selectListItem, harvestYearPlanResponse);
                bool success = RedirectCropGroupWitherror(model, harvestYearPlanResponse, selectListItem, fieldsAllowedForSecondCrop);
                if (!success)
                {
                    return RedirectToAction(_cropGroupsActionName, new { sessionId = model.SessionId });
                }
            }

            _cropLogic.SetCropToSession(model);
            if (!string.IsNullOrWhiteSpace(model.EncryptedIsCropUpdate) && model.IsComingFromRecommendation == true)
            {
                return RedirectToAction(_cropGroupName, new { sessionId = model.SessionId });
            }
            (IActionResult? result, _, _, _) = await BindCropDataForRedirect(model, _cropGroupsActionName);
            if (result != null)
            {
                return result;
            }

            return RedirectToAction(_cropFields, new { sessionId = model.SessionId });
        }
        model = ResetGrassProperties(model);

        return RedirectToAction(_cropTypes, new { sessionId = model.SessionId });
    }

    private bool RedirectCropGroupWitherror(PlanViewModel model, List<HarvestYearPlanResponse> harvestYearPlanResponse, List<SelectListItem> selectListItem, List<int> fieldsAllowedForSecondCrop)
    {
        bool success = true;
        if (model.CropTypeID != null)
        {
            _cropLogic.SetCropToSession(model);
            if (harvestYearPlanResponse.Count > 0)
            {
                var harvestFieldIds = harvestYearPlanResponse.Select(x => x.FieldID.ToString()).ToList();
                selectListItem = selectListItem.Where(x => !harvestFieldIds.Contains(x.Value) || fieldsAllowedForSecondCrop.Contains(int.Parse(x.Value))).ToList();
                if (selectListItem.Count == 0)
                {
                    TempData[_cropGroupErrorKey] = Resource.lblNoFieldsAreAvailable;
                    ViewBag.FieldOptions = harvestYearPlanResponse.Where(x => x.CropGroupName == model.PreviousCropGroupName).Select(x => x.FieldID).ToList();
                    success = false;

                }
            }
        }
        return success;
    }
    private PlanViewModel ResetGrassProperties(PlanViewModel model)
    {
        if (model.CropGroupId != (int)NMP.Commons.Enums.CropGroup.Grass)
        {
            model.CurrentSward = null;
            model.GrassSeason = null;
            model.GrassClassCounter = 0;
            model.GrassClassEncryptedCounter = null;
            model.GrassClassQuestion = null;
            model.DryMatterYieldCounter = 0;
            model.DryMatterYieldEncryptedCounter = null;
            model.SwardTypeId = null;
            model.SwardManagementId = null;
            model.PotentialCut = null;
            model.DefoliationSequenceId = null;
            if (model.Crops != null)
            {
                model.Crops.Where(x => x != null).ToList().ForEach(x => x.PreviousGrass = null);
            }

            model.FreshWeightYieldsPerField = null;
            model.IsPermanentSward = null;
            _cropLogic.SetCropToSession(model);
        }
        return model;
    }

    private async Task<(PlanViewModel, List<SelectListItem>, List<int>)> BindCropOrder(PlanViewModel model, List<SelectListItem> selectListItem, List<HarvestYearPlanResponse> harvestYearPlanResponse)
    {
        List<HarvestYearPlanResponse> cropPlanForFirstCropFilter = harvestYearPlanResponse;

        (List<int> fieldsAllowedForSecondCrop, _) = await FetchAllowedFieldsForSecondCrop(cropPlanForFirstCropFilter, model.Year ?? 0, model.CropTypeID ?? 0, model, string.IsNullOrWhiteSpace(model.EncryptedIsCropUpdate), model.Crops, model.FarmRB209CountryID ?? 3);
        PlanViewModel? cropData = _cropLogic.GetCropFromSession(model.SessionId);

        model.IsCropTypeChange = model.IsCropGroupChange || (cropData != null && cropData.CropTypeID != model.CropTypeID);

        if (harvestYearPlanResponse.Count > 0 || selectListItem.Count == 1)
        {
            var harvestFieldIds = harvestYearPlanResponse.Select(x => x.FieldID.ToString()).ToList();
            selectListItem = selectListItem.Where(x => !harvestFieldIds.Contains(x.Value) || fieldsAllowedForSecondCrop.Contains(int.Parse(x.Value))).ToList();
            if (!model.IsCheckAnswer && model.Crops != null && model.Crops.Count > 0)
            {
                foreach (var crop in model.Crops.Where(c => c.FieldID.HasValue))
                {
                    crop.CropOrder = fieldsAllowedForSecondCrop.Contains(crop.FieldID.Value) ? 2 : 1;
                }
            }

        }
        return (model, selectListItem, fieldsAllowedForSecondCrop);
    }
    [HttpGet]
    public async Task<IActionResult> CropTypes(Guid? sessionId)
    {
        _logger.LogTrace("Crop Controller : CropTypes() action called");

        try
        {
            PlanViewModel? model = _cropLogic.GetCropFromSession(sessionId);
            if (model == null)
            {
                _logger.LogError("Crop Controller : Session not found in CropTypes() action");
                return RedirectToDashboard();
            }
            BindNMPTFarmIdAndNameForNavigation(model);

            ViewBag.EncryptedHarvestYear = _farmDataProtector.Protect(model.Year.ToString());
            await FetchCroptypes(model);

            model.IsCropTypeChange = false;
            _cropLogic.SetCropToSession(model);
            return View(model);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Crop Controller: Exception in CropTypes() action : {Message} : {StackTrace}", ex.Message, ex.StackTrace);
            TempData[_cropGroupErrorKey] = ex.Message;
            return RedirectToAction(_cropGroupsActionName, new { sessionId = sessionId });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CropTypes(PlanViewModel model)
    {
        _logger.LogTrace("Crop Controller : CropTypes() post action called");
        try
        {
            model = await BindCropTypeId(model);

            ValidateCropTypes(model);
            BindNMPTFarmIdAndNameForNavigation(model);
            if (!ModelState.IsValid)
            {
                ViewBag.EncryptedHarvestYear = _farmDataProtector.Protect(model.Year.ToString());
                await FetchCroptypes(model);
                return View(model);
            }

            (IActionResult? result, PlanViewModel? cropData, List<HarvestYearPlanResponse> harvestYearPlanResponse, List<int> fieldsAllowedForSecondCrop) = await BindCropDataForRedirect(model, _cropTypes);
            if (result != null)
            {
                return result;
            }

            return await RedirectForCropType(model, cropData, harvestYearPlanResponse, fieldsAllowedForSecondCrop);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Crop Controller: Exception in CropTypes() post action : {Message} : {StackTrace}", ex.Message, ex.StackTrace);
            TempData[_cropTypeTempErrorName] = ex.Message;
            return View(model);
        }
    }

    private async Task<(IActionResult?, PlanViewModel?, List<HarvestYearPlanResponse>, List<int>)> BindCropDataForRedirect(PlanViewModel model, string actionName)
    {
        int farmID = Convert.ToInt32(_farmDataProtector.Unprotect(model.EncryptedFarmId));
        List<Field> allFields = await _fieldLogic.FetchFieldsByFarmId(farmID);
        List<Field> fieldList = new List<Field>(allFields);
        Error? error = null;
        (List<HarvestYearPlanResponse> harvestYearPlanResponse, error) = await _cropLogic.FetchHarvestYearPlansByFarmId(model.Year ?? 0, farmID);

        List<HarvestYearPlanResponse> cropPlanForFirstCropFilter = harvestYearPlanResponse;
        //filter list if update
        (fieldList, harvestYearPlanResponse) = await BindFieldList(fieldList, model, harvestYearPlanResponse);

        List<SelectListItem> selectListItem = fieldList.Select(f => new SelectListItem
        {
            Value = f.ID.ToString(),
            Text = f.Name
        }).ToList();

        PlanViewModel? cropData = _cropLogic.GetCropFromSession(model.SessionId);
        _cropLogic.SetCropToSession(model);
        List<int> fieldsAllowedForSecondCrop = new List<int>();


        if (!string.IsNullOrWhiteSpace(model.EncryptedIsCropUpdate))
        {
            (selectListItem, fieldsAllowedForSecondCrop) = await BindFieldListForUpdate(model, selectListItem, cropPlanForFirstCropFilter, allFields);
        }
        else
        {
            (selectListItem, fieldsAllowedForSecondCrop) = await FilterSelectListItemForFieldForInsert(model, selectListItem, harvestYearPlanResponse, cropPlanForFirstCropFilter);
        }


        model = BindCropOrder(model, cropData, harvestYearPlanResponse, selectListItem, fieldsAllowedForSecondCrop);
        _cropLogic.SetCropToSession(model);
        (selectListItem, model, IActionResult? result) = await ValidateSecondCrop(model, harvestYearPlanResponse, fieldsAllowedForSecondCrop, selectListItem, actionName);

        return (result, cropData, harvestYearPlanResponse, fieldsAllowedForSecondCrop);
    }
    private async Task<(List<SelectListItem>, List<int>)> FilterSelectListItemForFieldForInsert(PlanViewModel model, List<SelectListItem> selectListItem, List<HarvestYearPlanResponse> harvestYearPlanResponse, List<HarvestYearPlanResponse> cropPlanForFirstCropFilter)
    {
        //Fetch fields allowed for second crop based on first crop
        (List<int> fieldsAllowedForSecondCrop, _) = await FetchAllowedFieldsForSecondCrop(cropPlanForFirstCropFilter, model.Year ?? 0, model.CropTypeID ?? 0, model, !string.IsNullOrWhiteSpace(model.EncryptedIsCropUpdate), model.Crops, model.FarmRB209CountryID ?? 3);

        if (harvestYearPlanResponse.Count > 0 || selectListItem.Count == 1)
        {
            var harvestFieldIds = harvestYearPlanResponse.Select(x => x.FieldID.ToString()).ToList();
            selectListItem = selectListItem.Where(x => !harvestFieldIds.Contains(x.Value) || fieldsAllowedForSecondCrop.Contains(int.Parse(x.Value))).ToList();
        }
        return (selectListItem, fieldsAllowedForSecondCrop);
    }
    private static async Task<(List<Field>, List<HarvestYearPlanResponse>)> BindFieldList(List<Field> fieldList, PlanViewModel model, List<HarvestYearPlanResponse> harvestYearPlanResponseForFilter)
    {
        if (!string.IsNullOrWhiteSpace(model.EncryptedIsCropUpdate))
        {
            harvestYearPlanResponseForFilter = harvestYearPlanResponseForFilter.Where(x => x.CropGroupName == model.PreviousCropGroupName).ToList();
            fieldList = FilterFieldList(fieldList, harvestYearPlanResponseForFilter);
        }
        return (fieldList, harvestYearPlanResponseForFilter);
    }
    private async Task FetchCroptypes(PlanViewModel model)
    {
        if (model.CropGroupId != (int)NMP.Commons.Enums.CropGroup.Other)
        {
            List<CropTypeResponse> cropTypes = await _fieldLogic.FetchCropTypes(model.CropGroupId ?? 0, model.FarmRB209CountryID);
            ViewBag.CropTypeList = cropTypes;
        }
    }
    private void ValidateCropTypes(PlanViewModel model)
    {
        if (model.CropGroupId != (int)NMP.Commons.Enums.CropGroup.Other && model.CropGroupId != (int)NMP.Commons.Enums.CropGroup.Potatoes && model.CropTypeID == null)
        {
            ModelState.AddModelError("CropTypeID", string.Format(Resource.MsgSelectANameOfFieldBeforeContinuing, Resource.lblCropType.ToLower()));
        }
        if (model.CropGroupId == (int)NMP.Commons.Enums.CropGroup.Potatoes && model.CropTypeID == null)
        {
            ModelState.AddModelError("CropTypeID", Resource.MsgSelectAPotatoVarietyGroup);
        }
        //Other crop validation
        if (model.CropGroupId == (int)NMP.Commons.Enums.CropGroup.Other && model.OtherCropName == null)
        {
            ModelState.AddModelError("OtherCropName", string.Format(Resource.lblEnterTheCropName, Resource.lblCropType.ToLower()));
        }
    }
    private async Task<(List<SelectListItem>, PlanViewModel, IActionResult?)> ValidateSecondCrop(PlanViewModel model, List<HarvestYearPlanResponse> harvestYearPlanResponse, List<int> fieldsAllowedForSecondCrop, List<SelectListItem> selectListItem, string actionName)
    {
        if (model.CropTypeID != null)
        {
            (selectListItem, model, var result) = await FetchNoFieldsAreAvailable(model, harvestYearPlanResponse, fieldsAllowedForSecondCrop, selectListItem, actionName);
            if (result != null)
            {
                return (selectListItem, model, result);
            }
        }
        return (selectListItem, model, null);
    }
    private async Task<(List<SelectListItem>, PlanViewModel, IActionResult?)> FetchNoFieldsAreAvailable(PlanViewModel model, List<HarvestYearPlanResponse> harvestYearPlanResponse, List<int> fieldsAllowedForSecondCrop, List<SelectListItem> selectListItem, string actionName)
    {
        model.CropType = await _fieldLogic.FetchCropTypeById(model.CropTypeID.Value);
        _cropLogic.SetCropToSession(model);
        if (harvestYearPlanResponse.Count > 0)
        {
            if (string.IsNullOrWhiteSpace(model.EncryptedIsCropUpdate))
            {
                var harvestFieldIds = harvestYearPlanResponse.Select(x => x.FieldID.ToString()).ToList();
                selectListItem = selectListItem.Where(x => !harvestFieldIds.Contains(x.Value) || fieldsAllowedForSecondCrop.Contains(int.Parse(x.Value))).ToList();
            }
            if (selectListItem.Count == 0)
            {
                if (!string.IsNullOrWhiteSpace(model.EncryptedIsCropUpdate))
                {
                    model.CropTypeID = null;
                    model.CropType = null;
                    _cropLogic.SetCropToSession(model);
                }
                if (actionName.Equals(_cropTypes))
                {
                    TempData[_cropTypeTempErrorName] = Resource.lblNoFieldsAreAvailable;
                }
                else
                {
                    TempData[_cropGroupErrorKey] = Resource.lblNoFieldsAreAvailable;
                }
                ViewBag.FieldOptions = harvestYearPlanResponse.Where(x => x.CropGroupName == model.PreviousCropGroupName).Select(x => x.FieldID).ToList();
                return (selectListItem, model, RedirectToAction(actionName, new { sessionId = model.SessionId }));
            }
        }
        return (selectListItem, model, null);
    }
    private async Task<IActionResult> RedirectForCropType(PlanViewModel model, PlanViewModel? cropData, List<HarvestYearPlanResponse> harvestYearPlanResponse, List<int> fieldsAllowedForSecondCrop)
    {
        if (model.IsCheckAnswer)
        {
            if (cropData != null && cropData.CropTypeID == model.CropTypeID && !model.IsCropGroupChange)
            {
                ViewBag.FieldOptions = harvestYearPlanResponse.Where(x => x.CropGroupName == model.PreviousCropGroupName).Select(x => x.FieldID).ToList();
                return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
            }
            else
            {
                model = await BindCropData(model, fieldsAllowedForSecondCrop);
                for (int i = 0; i < model.Crops?.Count; i++)
                {
                    model.Crops[i].CropTypeID = model.CropTypeID.Value;
                    model.Crops[i].CropInfo1 = null;
                    model.Crops[i].CropInfo2 = null;
                }
                ViewBag.FieldOptions = harvestYearPlanResponse.Where(x => x.CropGroupName == model.PreviousCropGroupName).Select(x => x.FieldID).ToList();
                _cropLogic.SetCropToSession(model);

            }
        }
        if (!string.IsNullOrWhiteSpace(model.EncryptedIsCropUpdate) && model.IsComingFromRecommendation == true)
        {
            return RedirectToAction(_cropGroupName, new { sessionId = model.SessionId });
        }
        return RedirectToAction(_cropFields, new { sessionId = model.SessionId });
    }

    private async Task<PlanViewModel> BindCropData(PlanViewModel model, List<int> fieldsAllowedForSecondCrop)
    {
        if (model.Crops != null && model.Crops.Count > 0)
        {
            var allowedFields = fieldsAllowedForSecondCrop ?? new List<int>();
            bool hasAllowedFields = allowedFields.Any();

            var cropsToRemove = model.Crops
            .Where(crop =>
                crop.CropOrder == 2 &&
                (!hasAllowedFields ||
                 !allowedFields.Contains(crop.FieldID.Value)))
            .ToList();

            if (model.FieldList?.Any() == true)
            {
                foreach (var fieldId in cropsToRemove
                             .Where(c => c?.FieldID != null)
                             .Select(c => c.FieldID.Value.ToString()))
                {
                    model.FieldList.Remove(fieldId);
                }

                if (cropsToRemove.Any())
                {
                    model.CropGroupName = string.Empty;
                }
            }
            model.Crops.RemoveAll(crop => cropsToRemove.Contains(crop));
        }

        model = ResetCropInfoProperty(model);
        model.CropType = await _fieldLogic.FetchCropTypeById(model.CropTypeID.Value);
        return model;
    }
    private static PlanViewModel ResetCropInfoProperty(PlanViewModel model)
    {
        model.CropInfo1 = null;
        model.CropInfo2 = null;
        model.CropInfo1Name = null;
        model.CropInfo2Name = null;
        return model;
    }
    private static PlanViewModel BindCropOrder(PlanViewModel model, PlanViewModel? cropData, List<HarvestYearPlanResponse> harvestYearPlanResponse, List<SelectListItem> selectListItem, List<int> fieldsAllowedForSecondCrop)
    {
        model.IsCropTypeChange = model.IsCropGroupChange || (cropData != null && cropData.CropTypeID != model.CropTypeID);

        if ((harvestYearPlanResponse.Any() || selectListItem.Count == 1) &&
            string.IsNullOrWhiteSpace(model.EncryptedIsCropUpdate) && !model.IsCheckAnswer
            && (model.Crops != null && model.Crops.Count > 0))
        {
            foreach (var crop in model.Crops)
            {
                if (crop.FieldID != null)
                {
                    crop.CropOrder = fieldsAllowedForSecondCrop.Contains(crop.FieldID.Value) ? 2 : 1;
                }
            }
        }
        return model;
    }
    [HttpGet]
    public IActionResult VarietyName(Guid? sessionId)
    {
        _logger.LogTrace("Crop Controller : VarietyName() action called");
        PlanViewModel? model = _cropLogic.GetCropFromSession(sessionId);
        try
        {
            if (model == null)
            {
                _logger.LogError("Crop Controller : Session not found in VarietyName() action");
                return RedirectToDashboard();
            }
            BindNMPTFarmIdAndNameForNavigation(model);
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Crop Controller : Exception in VarietyName() post action : {Message} : {StackTrace}", ex.Message, ex.StackTrace);
            TempData["CropGroupNameError"] = ex.Message;
            return RedirectToAction(_cropGroupName, new { sessionId = sessionId });
        }
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VarietyName(PlanViewModel model)
    {
        _logger.LogTrace("Crop Controller : VarietyName() post action called");
        try
        {
            BindNMPTFarmIdAndNameForNavigation(model);
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (!string.IsNullOrWhiteSpace(model.Variety))
            {
                for (int i = 0; i < model.Crops.Count; i++)
                {
                    model.Crops[i].Variety = model.Variety;
                }
            }
            _cropLogic.SetCropToSession(model);

            if (model.IsCheckAnswer)
            {
                for (int i = 0; i < model.Crops.Count; i++)
                {
                    model.Crops[i].Variety = model.Variety;
                    _cropLogic.SetCropToSession(model);
                }

                if (model.IsCropTypeChange || model.IsAnyChangeInField)
                {
                    return RedirectToAction(_sowingDateQuestion, new { sessionId = model.SessionId });
                }
                return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
            }
            return await Task.FromResult(RedirectToAction(_sowingDateQuestion, new { sessionId = model.SessionId }));
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Crop Controller : Exception in VarietyName() post action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["ErrorOnVariety"] = ex.Message;
            return View(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> CropFields(Guid? sessionId)
    {
        _logger.LogTrace("Crop Controller : CropFields() action called");
        PlanViewModel? model = _cropLogic.GetCropFromSession(sessionId);
        try
        {
            if (model == null)
            {
                _logger.LogError("Crop Controller : Session not found in CropFields() action");
                return RedirectToDashboard();
            }
            BindNMPTFarmIdAndNameForNavigation(model);

            Error? error = null;
            int farmID = Convert.ToInt32(_farmDataProtector.Unprotect(model.EncryptedFarmId));
            List<Field> allFields = await _fieldLogic.FetchFieldsByFarmId(farmID);
            List<Field> fieldList = new List<Field>(allFields);
            List<HarvestYearPlanResponse> harvestYearPlanResponse = new List<HarvestYearPlanResponse>();
            (harvestYearPlanResponse, error) = await _cropLogic.FetchHarvestYearPlansByFarmId(model.Year.Value, Convert.ToInt32(_farmDataProtector.Unprotect(model.EncryptedFarmId)));
            List<HarvestYearPlanResponse> cropPlanForFirstCropFilter = harvestYearPlanResponse;
            (fieldList, harvestYearPlanResponse) = FilterFieldListForCropUpdate(model, fieldList, harvestYearPlanResponse);

            List<SelectListItem> selectListItem = fieldList.Select(f => new SelectListItem
            {
                Value = f.ID.ToString(),
                Text = f.Name
            }).ToList();

            List<int> fieldsAllowedForSecondCrop = new List<int>();


            if (!string.IsNullOrWhiteSpace(model.EncryptedIsCropUpdate))
            {
                if (model.FieldList != null && (model.IsCropGroupChange || model.IsCropTypeChange))
                {
                    selectListItem.RemoveAll(item => !model.FieldList.Contains(item.Value));
                }
                (selectListItem, fieldsAllowedForSecondCrop) = await BindFieldListForUpdate(model, selectListItem, cropPlanForFirstCropFilter, allFields);
            }
            else
            {
                (selectListItem, fieldsAllowedForSecondCrop) = await FilterSelectListItemForFieldForInsert(model, selectListItem, harvestYearPlanResponse, cropPlanForFirstCropFilter);

            }

            ViewBag.fieldList = selectListItem.Count > 0 ? selectListItem.OrderBy(x => x.Text).ToList() : null;
            if (model.IsAnyChangeInField)
            {
                model.IsAnyChangeInField = false;
                _cropLogic.SetCropToSession(model);
            }
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Crop Controller : Exception in CropFields() action : {Message} : {StackTrace}", ex.Message, ex.StackTrace);
            TempData[_cropTypeTempErrorName] = ex.Message;
            return RedirectToAction(_cropTypes, new { sessionId = sessionId });
        }
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CropFields(PlanViewModel model)
    {
        _logger.LogTrace("Crop Controller : CropFields() post action called");
        try
        {
            Error? error = null;
            BindNMPTFarmIdAndNameForNavigation(model);
            int farmID = Convert.ToInt32(_farmDataProtector.Unprotect(model.EncryptedFarmId));
            List<Field> allFields = await _fieldLogic.FetchFieldsByFarmId(farmID);
            List<HarvestYearPlanResponse> harvestYearPlanResponseForFilter = new List<HarvestYearPlanResponse>();
            List<Field> fieldList = new List<Field>(allFields);
            (harvestYearPlanResponseForFilter, error) = await _cropLogic.FetchHarvestYearPlansByFarmId(model.Year.Value, Convert.ToInt32(_farmDataProtector.Unprotect(model.EncryptedFarmId)));
            List<HarvestYearPlanResponse> cropPlanForFirstCropFilter = harvestYearPlanResponseForFilter;
            (fieldList, harvestYearPlanResponseForFilter) = FilterFieldListForCropUpdate(model, fieldList, harvestYearPlanResponseForFilter);
            List<SelectListItem> selectListItem = fieldList.Select(f => new SelectListItem
            {
                Value = f.ID.ToString(),
                Text = f.Name
            }).ToList();
            List<int> fieldsAllowedForSecondCrop = new List<int>();

            if (!string.IsNullOrWhiteSpace(model.EncryptedIsCropUpdate))
            {
                if (model.FieldList != null)
                {
                    selectListItem.RemoveAll(item => !model.FieldList.Contains(item.Value));
                }

                (selectListItem, fieldsAllowedForSecondCrop) = await BindFieldListForUpdate(model, selectListItem, cropPlanForFirstCropFilter, allFields);
            }
            else
            {
                //Fetch fields allowed for second crop based on first crop

                (selectListItem, fieldsAllowedForSecondCrop) = await FilterSelectListItemForFieldForInsert(model, selectListItem, harvestYearPlanResponseForFilter, cropPlanForFirstCropFilter);
            }
            ValidateFieldSelection(model);
            if (!ModelState.IsValid)
            {
                ViewBag.fieldList = selectListItem.Count > 0 ? selectListItem.OrderBy(x => x.Text).ToList() : null;
                return View(model);
            }

            PlanViewModel? planViewModel = _cropLogic.GetCropFromSession(model.SessionId);
            bool success = BuildCropList(model, allFields, harvestYearPlanResponseForFilter, fieldsAllowedForSecondCrop, selectListItem);
            if (!success)
            {
                return RedirectToAction("FarmList", "Farm", new { sessionId = model.SessionId });
            }
            (model, var redirect, bool matchFound) = BindSowingOrYieldProperty(model, planViewModel);
            if (redirect != null)
            {
                return RedirectToDashboard();
            }
            return RedirectForField(model, harvestYearPlanResponseForFilter, matchFound);

        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Crop Controller : Exception in CropFields() post action : {Message} : {StackTrace}", ex.Message, ex.StackTrace);
            TempData[_errorOnSelectField] = ex.Message;
            return View(model);
        }
    }
    private async Task<(List<SelectListItem>, List<int>)> BindFieldListForUpdate(PlanViewModel model, List<SelectListItem> selectListItem, List<HarvestYearPlanResponse> cropPlanForFirstCropFilter, List<Field> allFields)
    {
        List<int> fieldsAllowedForSecondCrop = new List<int>();
        List<Field> allFieldList = new List<Field>(allFields);
        if (allFieldList.Count > 0 && string.IsNullOrWhiteSpace(model.EncryptedFieldId))
        {
            selectListItem.Clear();
            allFieldList.RemoveAll(field => cropPlanForFirstCropFilter
                     .Any(x => x.FieldID == field.ID));
            selectListItem.AddRange(from field in allFieldList
                                    where !selectListItem.Any(x => x.Value == field.ID.ToString())
                                    select new SelectListItem
                                    {
                                        Value = field.ID.ToString(),
                                        Text = field.Name
                                    });
            if (cropPlanForFirstCropFilter.Count > 0)
            {
                
                var fieldIdsToRemove = cropPlanForFirstCropFilter
     .GroupBy(x => x.FieldID)
     .Where(g => g.Count(x => x.CropGroupName != model.PreviousCropGroupName) == 2)
     .Select(g => g.Key)
     .ToList();

                cropPlanForFirstCropFilter.RemoveAll(x => fieldIdsToRemove.Contains(x.FieldID));

                cropPlanForFirstCropFilter = cropPlanForFirstCropFilter
                    .DistinctBy(x => x.FieldID)
                    .ToList();
            }
            foreach (var cropPlans in cropPlanForFirstCropFilter)
            {
                List<Crop> cropsResponse = await _cropLogic.FetchCropsByFieldId(cropPlans.FieldID);
                int cropPlanCount = cropsResponse.Count(x => x.Year == model.Year && !x.Confirm);
                Crop? firstCrop = cropsResponse.FirstOrDefault(x => x.Year == model.Year && x.CropOrder == 1);
                Crop? crop = cropsResponse.FirstOrDefault(x => x.Year == model.Year && x.CropGroupName != model.PreviousCropGroupName);
                if (firstCrop != null)
                {
                    (selectListItem, fieldsAllowedForSecondCrop) = await AddItemInSelectedListAndSecondCropList(model, selectListItem, fieldsAllowedForSecondCrop, cropPlanCount, firstCrop, crop);
                }
            }
        }
        if (selectListItem.Count > 0)
        {
            selectListItem = selectListItem.DistinctBy(x => x.Value).ToList();
        }

        return (selectListItem, fieldsAllowedForSecondCrop);
    }

    private async Task<(List<SelectListItem>, List<int>)> AddItemInSelectedListAndSecondCropList(PlanViewModel model, List<SelectListItem> selectListItem, List<int> fieldsAllowedForSecondCrop, int cropPlanCount, Crop firstCrop, Crop? crop)
    {
        if (((cropPlanCount == 2 || crop?.CropOrder == 1) && (cropPlanCount == 2 && firstCrop.CropOrder != 1))|| firstCrop.ID == crop?.ID)
        {
            List<int> secondCropList = await _cropLogic.FetchSecondCropListByFirstCropId(firstCrop.CropTypeID??0, model.FarmRB209CountryID ?? 3);
            if (secondCropList.Contains(model.CropTypeID ?? 0))
            {
                var field = await _fieldLogic.FetchFieldByFieldId(firstCrop.FieldID ?? 0);
                selectListItem.Add(new SelectListItem
                {
                    Value = field.ID.ToString(),
                    Text = field.Name
                });
                fieldsAllowedForSecondCrop.Add(firstCrop.FieldID??0);
            }
        }
        else if ((cropPlanCount == 1 || (cropPlanCount == 2 && firstCrop.CropOrder == 1)) && firstCrop.ID != crop?.ID)
        {
            var field = await _fieldLogic.FetchFieldByFieldId(firstCrop.FieldID ?? 0);
            selectListItem.Add(new SelectListItem
            {
                Value = field.ID.ToString(),
                Text = field.Name
            });
        }
        return (selectListItem, fieldsAllowedForSecondCrop);
    }

    private async Task<(List<SelectListItem>, List<int>)> FilterSelectListItemForFieldForUpdate(PlanViewModel model, List<SelectListItem> selectListItem, List<HarvestYearPlanResponse> harvestYearPlanResponse, List<HarvestYearPlanResponse> cropPlanForFirstCropFilter, List<Field> allFields)
    {

        List<Field> allFieldList = new List<Field>(allFields);
        if (allFieldList.Count > 0 && string.IsNullOrWhiteSpace(model.EncryptedFieldId))
        {
            var fieldIdsToRemove = harvestYearPlanResponse
                .Select(x => x.FieldID)
                .ToList();
            allFieldList.RemoveAll(field => cropPlanForFirstCropFilter
                     .Any(x => x.FieldID == field.ID));
            cropPlanForFirstCropFilter.RemoveAll(field => fieldIdsToRemove.Contains(field.FieldID));
            selectListItem.AddRange(from field in allFieldList
                                    where !selectListItem.Any(x => x.Value == field.ID.ToString())
                                    select new SelectListItem
                                    {
                                        Value = field.ID.ToString(),
                                        Text = field.Name
                                    });
        }
        (List<int> fieldsAllowedForSecondCrop, List<int> fieldRemoveList) = await FetchAllowedFieldsForSecondCrop(cropPlanForFirstCropFilter, model.Year ?? 0, model.CropTypeID ?? 0, model, !string.IsNullOrWhiteSpace(model.EncryptedIsCropUpdate), model.Crops, model.FarmRB209CountryID ?? 3);
        selectListItem = BindSelectItemList(fieldsAllowedForSecondCrop, fieldRemoveList, selectListItem, allFields);
        return (selectListItem, fieldsAllowedForSecondCrop);
    }
    private bool BuildCropList(
    PlanViewModel model,
    List<Field> allFields, List<HarvestYearPlanResponse> harvestYearPlanResponseForFilter,
    List<int> fieldsAllowedForSecondCrop, List<SelectListItem> selectListItem)
    {
        if (model.FieldList?.Count > 0)
        {
            if (model.FieldList.Contains(Resource.lblSelectAll))
            {
                model.FieldList = selectListItem.Where(item => item.Value != Resource.lblSelectAll).Select(item => item.Value).ToList();
            }
            model.Crops = new List<Crop>();
            int counter = 1;
            foreach (var field in model.FieldList)
            {
                int fieldId = Convert.ToInt32(field);
                var crop = new Crop
                {
                    Year = model.Year.Value,
                    CropTypeID = model.CropTypeID,
                    OtherCropName = model.OtherCropName,
                    FieldID = fieldId,
                    Variety = model.Variety,
                    EncryptedCounter = _fieldDataProtector.Protect(counter.ToString()),
                    CropOrder = fieldsAllowedForSecondCrop.Contains(fieldId) ? 2 : 1
                };
                counter++;
                crop = BindCropInfoOneTwoOrCropGroupName(model, crop, harvestYearPlanResponseForFilter, allFields, fieldId);
                (crop, var result) = BindSowingDateAndYield(crop, fieldId, model.SessionId);
                if (result != null)
                {
                    return false;
                }
                model.Crops.Add(crop);
                if (model.FieldList.Count == 1)
                {
                    Field? defaultField = allFields.FirstOrDefault(x => x.ID == fieldId);
                    model.FieldName = defaultField?.Name;
                }
            }
            _cropLogic.SetCropToSession(model);
        }
        return true;
    }
    private void ValidateFieldSelection(PlanViewModel model)
    {
        if (model.FieldList == null || model.FieldList.Count == 0)
        {
            ModelState.AddModelError("FieldList",
                string.Format(Resource.MsgSelectANameOfFieldBeforeContinuing, Resource.lblField.ToLower()));
        }
    }
    private (PlanViewModel, IActionResult?, bool) BindSowingOrYieldProperty(PlanViewModel model, PlanViewModel? planViewModel)
    {
        bool matchFound = false;
        if (model.IsCheckAnswer && (!model.IsCropGroupChange) && (!model.IsCropTypeChange))
        {
            if (planViewModel?.Crops?.Any() == true && model.Crops != null)
            {
                (model, matchFound) = BindSowingOrYieldQuestionProperty(model, planViewModel);
            }
            else
            {
                _logger.LogError("Crop Controller : Session not found in CropFields() post action");
                return (model, RedirectToDashboard(), matchFound);
            }
        }

        return (model, null, matchFound);
    }

    private (PlanViewModel, bool) BindSowingOrYieldQuestionProperty(PlanViewModel model, PlanViewModel? planViewModel)
    {
        bool matchFound = false;
        bool isSingleCrop = model.Crops.Count == 1;
        matchFound = model.Crops.All(crop1 => planViewModel.Crops.Any(crop2 => crop2.FieldID == crop1.FieldID));
        if (matchFound && isSingleCrop)
        {
            if (model.SowingDateQuestion != (int)NMP.Commons.Enums.SowingDateQuestion.NoIWillEnterTheDateLater)
            {
                model.SowingDateQuestion = (int)NMP.Commons.Enums.SowingDateQuestion.YesIHaveASingleDateForAllTheseFields;
            }
            model.YieldQuestion = (int)NMP.Commons.Enums.YieldQuestion.EnterASingleFigureForAllTheseFields;
            _cropLogic.SetCropToSession(model);
        }
        if (!matchFound || model.Crops.Count != planViewModel.Crops.Count)
        {
            model.IsAnyChangeInField = true;
        }

        if ((model.SowingDateQuestion == (int)NMP.Commons.Enums.SowingDateQuestion.YesIHaveDifferentDatesForEachOfTheseFields ||
           model.YieldQuestion == (int)NMP.Commons.Enums.YieldQuestion.EnterDifferentFiguresForEachField) &&
           isSingleCrop)
        {
            model.SowingDateQuestion = model.SowingDateQuestion == (int)NMP.Commons.Enums.SowingDateQuestion.YesIHaveDifferentDatesForEachOfTheseFields ? null : model.SowingDateQuestion;
            model.YieldQuestion = (int)NMP.Commons.Enums.YieldQuestion.EnterASingleFigureForAllTheseFields;
            _cropLogic.SetCropToSession(model);
        }
        return (model, matchFound);
    }
    private IActionResult RedirectForField(PlanViewModel model, List<HarvestYearPlanResponse> harvestYearPlanResponseForFilter, bool matchFound)
    {
        if (harvestYearPlanResponseForFilter?.Count > 0)
        {
            var fieldIds = harvestYearPlanResponseForFilter.Select(x => x.FieldID.ToString()).ToList();

            model.IsAnyChangeInField = fieldIds.Except(model.FieldList ?? new List<string>()).Any() || (model.FieldList ?? new List<string>()).Except(fieldIds).Any();
        }

        _cropLogic.SetCropToSession(model);
        if (!string.IsNullOrWhiteSpace(model.EncryptedIsCropUpdate) && model.IsAnyChangeInField)
        {
            return (RedirectToAction("AddOrRemoveField", new { sessionId = model.SessionId }));
        }
        if (matchFound && (!model.IsAnyChangeInField) && model.IsCheckAnswer && (!model.IsCropGroupChange) && (!model.IsCropTypeChange))
        {
            _cropLogic.SetCropToSession(model);
            return (RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId }));
        }
        return RedirectToAction(_cropGroupName, new { sessionId = model.SessionId });
    }
    private (Crop, IActionResult?) BindSowingDateAndYield(Crop crop, int fieldId, Guid sessionId)
    {
        PlanViewModel? planViewModel = _cropLogic.GetCropFromSession(sessionId);
        if (planViewModel != null)
        {
            if (planViewModel.Crops != null && planViewModel.Crops.Count > 0)
            {
                for (int i = 0; i < planViewModel.Crops.Count; i++)
                {
                    if (planViewModel.Crops[i].FieldID == fieldId)
                    {
                        crop.SowingDate = planViewModel.Crops[i].SowingDate;
                        crop.Yield = planViewModel.Crops[i].Yield;
                        crop.PreviousGrass = planViewModel.Crops[i].PreviousGrass;
                        break;
                    }
                }
            }
        }
        else
        {
            _logger.LogError("Crop Controller : Session not found in CropFields() post action");
            return (crop, RedirectToDashboard());
        }
        return (crop, null);
    }

    private static Crop BindCropInfoOneTwoOrCropGroupName(PlanViewModel model, Crop crop, List<HarvestYearPlanResponse> harvestYearPlanResponseForFilter, List<Field> allFields, int fieldId)
    {
        if (!string.IsNullOrWhiteSpace(model.EncryptedIsCropUpdate) && harvestYearPlanResponseForFilter != null && harvestYearPlanResponseForFilter.Any(x => x.FieldID == fieldId))
        {

            crop.ID = harvestYearPlanResponseForFilter.Where(x => x.FieldID == fieldId).Select(x => x.CropID).FirstOrDefault();
            crop.CropOrder = harvestYearPlanResponseForFilter.Where(x => x.FieldID == fieldId).Select(x => x.CropOrder).FirstOrDefault();

        }
        crop.FieldName = allFields.Where(x => x.ID == fieldId).Select(x => x.Name).FirstOrDefault();
        if (model.CropInfo1.HasValue)
        {
            crop.CropInfo1 = model.CropInfo1.Value;
        }
        if (model.CropInfo2.HasValue)
        {
            crop.CropInfo2 = model.CropInfo2.Value;
        }
        if (!string.IsNullOrWhiteSpace(model.CropGroupName))
        {
            crop.CropGroupName = model.CropGroupName;
        }
        return crop;
    }
    private static (List<Field>, List<HarvestYearPlanResponse>) FilterFieldListForCropUpdate(PlanViewModel model, List<Field> fieldList, List<HarvestYearPlanResponse> harvestYearPlanResponse)
    {
        if (harvestYearPlanResponse.Count > 0 && !string.IsNullOrWhiteSpace(model.EncryptedIsCropUpdate))
        {
            harvestYearPlanResponse = harvestYearPlanResponse.Where(x => x.CropGroupName == model.PreviousCropGroupName).ToList();
            fieldList = FilterFieldList(fieldList, harvestYearPlanResponse);

        }
        return (fieldList, harvestYearPlanResponse);
    }
    private static List<SelectListItem> BindSelectItemList(List<int> fieldsAllowedForSecondCrop, List<int> fieldRemoveList, List<SelectListItem> selectListItem, List<Field> allFields)
    {
        foreach (var removeFieldId in fieldRemoveList)
        {
            selectListItem.RemoveAll(x => x.Value == removeFieldId.ToString());
        }

        if (fieldsAllowedForSecondCrop.Any(addFieldId => !selectListItem.Any(x => x.Value == addFieldId.ToString())))
        {
            selectListItem.AddRange(from int addFieldId in fieldsAllowedForSecondCrop
                                    where !selectListItem.Any(x => x.Value == addFieldId.ToString())
                                    select new SelectListItem
                                    {
                                        Value = addFieldId.ToString(),
                                        Text = allFields.Where(x => x.ID == addFieldId).Select(x => x.Name).FirstOrDefault()
                                    });
        }
        return selectListItem;
    }
    private static List<Field> FilterFieldList(List<Field> fieldList, List<HarvestYearPlanResponse> harvestYearPlanResponseForFilter)
    {
        if (harvestYearPlanResponseForFilter != null)
        {
            var fieldIds = harvestYearPlanResponseForFilter.Select(x => x.FieldID).ToList();
            fieldList = fieldList.Where(x => fieldIds.Contains(x.ID.Value)).ToList();
        }
        return fieldList;
    }
    [HttpGet]
    public async Task<IActionResult> SowingDateQuestion(Guid? sessionId)
    {
        _logger.LogTrace("Crop Controller : SowingDateQuestion() action called");
        PlanViewModel? model = _cropLogic.GetCropFromSession(sessionId);
        try
        {
            if (model == null)
            {
                _logger.LogError("Crop Controller : Session not found in SowingDateQuestion() action");
                return RedirectToDashboard();
            }
            BindNMPTFarmIdAndNameForNavigation(model);

            if (model.IsQuestionChange)
            {
                model.IsQuestionChange = false;
                _cropLogic.SetCropToSession(model);
            }
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Crop Controller : Exception in SowingDateQuestion() action : {Message} : {StackTrace}", ex.Message, ex.StackTrace);
            TempData[_errorOnSelectField] = ex.Message;
            return RedirectToAction(_cropFields, new { sessionId = sessionId });
        }
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult SowingDateQuestion(PlanViewModel model)
    {
        _logger.LogTrace("Crop Controller : SowingDateQuestion() action called");
        model = ValidateSowingDateQuestion(model);
        BindNMPTFarmIdAndNameForNavigation(model);

        if (!ModelState.IsValid)
        {
            return View(model);
        }
        try
        {
            var redirect = HandleCheckAnswerFlowForSowingDateQuestion(model);
            if (redirect != null)
            {
                return redirect;
            }

            _cropLogic.SetCropToSession(model);
            return BindSowingDateQuestion(model);
        }
        catch (Exception ex)
        {
            TempData["SowingDateQuestionError"] = ex.Message;
            return View(model);
        }
    }
    private IActionResult? HandleCheckAnswerFlowForSowingDateQuestion(PlanViewModel model)
    {
        if (!model.IsCheckAnswer)
        {
            return null;
        }

        var sessionModel = _cropLogic.GetCropFromSession(model.SessionId);

        if (sessionModel == null)
        {
            _logger.LogError("Crop Controller : Session not found in SowingDateQuestion() post action");
            return RedirectToDashboard();
        }

        if (IsSameSowingQuestionWithNoChanges(sessionModel, model))
        {
            return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
        }

        if (sessionModel.SowingDateQuestion != model.SowingDateQuestion)
        {
            model.IsQuestionChange = true;
            model.SowingDateCurrentCounter = 0;
        }

        return null;
    }
    private static bool IsSameSowingQuestionWithNoChanges(PlanViewModel oldModel, PlanViewModel newModel)
    {
        return oldModel.SowingDateQuestion == newModel.SowingDateQuestion &&
               !newModel.IsAnyChangeInField &&
               !newModel.IsCropGroupChange &&
               !newModel.IsCropTypeChange && !newModel.IsPermanentSwardChange;
    }
    private PlanViewModel ValidateSowingDateQuestion(PlanViewModel model)
    {
        if (model.SowingDateQuestion == null)
        {
            ModelState.AddModelError(_sowingDateQuestion, Resource.MsgSelectAnOptionBeforeContinuing);
        }

        return model;
    }
    private IActionResult BindSowingDateQuestion(PlanViewModel model)
    {
        bool isNoDateOption = model.SowingDateQuestion ==
                              (int)NMP.Commons.Enums.SowingDateQuestion.NoIWillEnterTheDateLater;

        if (isNoDateOption)
        {
            return HandleNoDateOption(model);
        }

        return HandleDateEntryOption(model);
    }
    private IActionResult HandleNoDateOption(PlanViewModel model)
    {
        ResetSowingDates(model);
        _cropLogic.SetCropToSession(model);

        if (IsCheckAnswerValid(model))
            return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });

        if (IsGrass(model))
            return RedirectToAction(_swardType, new { sessionId = model.SessionId });

        return RedirectToAction(_yieldQuestion, new { sessionId = model.SessionId });
    }
    private IActionResult HandleDateEntryOption(PlanViewModel model)
    {
        if (model.IsCheckAnswer)
        {
            model.SowingDateCurrentCounter = 0;
            _cropLogic.SetCropToSession(model);
        }

        return RedirectToAction(_sowingDate, new { sessionId = model.SessionId });
    }
    private static void ResetSowingDates(PlanViewModel model)
    {
        if (model.Crops == null) return;

        foreach (var crop in model.Crops)
        {
            crop.SowingDate = null;
        }
    }
    private static bool IsCheckAnswerValid(PlanViewModel model)
    {
        return model.IsCheckAnswer &&
               !model.IsAnyChangeInField &&
               !model.IsCropGroupChange &&
               !model.IsCropTypeChange &&!model.IsPermanentSwardChange&&
               !model.IsCurrentSwardChange;
    }

    private static bool IsGrass(PlanViewModel model)
    {
        return model.CropGroupId == (int)NMP.Commons.Enums.CropGroup.Grass;
    }
    [HttpGet]
    public async Task<IActionResult> SowingDate(string q, Guid? sessionId)
    {
        _logger.LogTrace("Crop Controller : SowingDate action called");
        PlanViewModel? model = _cropLogic.GetCropFromSession(sessionId);
        if (model == null)
        {
            _logger.LogError("Crop Controller : Session not found in SowingDate() action");
            return RedirectToDashboard();
        }
        BindNMPTFarmIdAndNameForNavigation(model);
        try
        {
            if (string.IsNullOrWhiteSpace(q) && model.Crops != null && model.Crops.Count > 0)
            {
                model.SowingDateEncryptedCounter = _fieldDataProtector.Protect(model.SowingDateCurrentCounter.ToString());
                if (model.SowingDateCurrentCounter == 0)
                {
                    model.FieldID = model.Crops[0].FieldID.Value;
                }
                _cropLogic.SetCropToSession(model);
            }
            else if (!string.IsNullOrWhiteSpace(q) && (model.Crops != null && model.Crops.Count > 0))
            {
                int itemCount = Convert.ToInt32(_fieldDataProtector.Unprotect(q));
                int index = itemCount - 1;//index of list
                if (itemCount == 0)
                {
                    model.SowingDateCurrentCounter = 0;
                    model.SowingDateEncryptedCounter = string.Empty;
                    _cropLogic.SetCropToSession(model);
                    return RedirectToAction(_sowingDateQuestion, new { sessionId = model.SessionId });
                }
                model.FieldID = model.Crops[index].FieldID.Value;
                model.FieldName = (await _fieldLogic.FetchFieldByFieldId(model.Crops[index].FieldID.Value)).Name;
                model.SowingDateCurrentCounter = index;
                model.SowingDateEncryptedCounter = _fieldDataProtector.Protect(model.SowingDateCurrentCounter.ToString());
            }
        }
        catch (Exception ex)
        {
            TempData["SowingDateQuestionError"] = ex.Message;
            return RedirectToAction(_sowingDateQuestion, new { sessionId = model.SessionId });
        }
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SowingDate(PlanViewModel model)
    {
        _logger.LogTrace("Crop Controller : SowingDate() post action called");
        try
        {
            model = await ValidateSowingDatePost(model);
            BindNMPTFarmIdAndNameForNavigation(model);
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var result = BindSowingDateData(model);
            if (result != null)
            {
                return result;
            }

            return RedirectSowingDate(model);

        }
        catch (Exception ex)
        {
            TempData[_sowingDateError] = ex.Message;
            return View(model);
        }
    }

    private IActionResult? BindSowingDateData(PlanViewModel model)
    {
        if (model.SowingDateQuestion == (int)NMP.Commons.Enums.SowingDateQuestion.YesIHaveDifferentDatesForEachOfTheseFields)
        {
            (model, var result) = BindSowingDateAreDifferent(model);
            if (result != null)
            {
                return result;
            }
        }
        else if (model.SowingDateQuestion == (int)NMP.Commons.Enums.SowingDateQuestion.YesIHaveASingleDateForAllTheseFields)
        {
            (model, var result) = BindSowingDateWhenSingle(model);
            if (result != null)
            {
                return result;
            }
        }
        return null;
    }
    private IActionResult RedirectSowingDate(PlanViewModel model)
    {
        if (model.SowingDateCurrentCounter == model.Crops.Count)
        {
            if (model.IsCheckAnswer && (!model.IsAnyChangeInField) && !model.IsPermanentSwardChange)
            {
                return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
            }
            if (model.CropGroupId == (int)NMP.Commons.Enums.CropGroup.Grass)
            {
                if (model.IsCheckAnswer && !model.IsCropGroupChange && !model.IsAnyChangeInField && !model.IsCurrentSwardChange && !model.IsPermanentSwardChange)
                {
                    return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
                }
                return RedirectToAction(_swardType, new { sessionId = model.SessionId });
            }
            return RedirectToAction(_yieldQuestion, new { sessionId = model.SessionId });
        }
        else
        {
            return View(model);
        }
    }
    private (PlanViewModel, IActionResult?) BindSowingDateAreDifferent(PlanViewModel model)
    {
        for (int i = 0; i < model.Crops.Count; i++)
        {
            if (model.FieldID == model.Crops[i].FieldID.Value)
            {
                model.SowingDateCurrentCounter++;
                if (i + 1 < model.Crops.Count)
                {
                    model.FieldID = model.Crops[i + 1].FieldID.Value;
                }

                break;
            }
        }

        model.SowingDateEncryptedCounter = _fieldDataProtector.Protect(model.SowingDateCurrentCounter.ToString());
        _cropLogic.SetCropToSession(model);
        if (model.IsCheckAnswer && (!model.IsAnyChangeInField) && (!model.IsQuestionChange) && (!model.IsCropGroupChange) && (!model.IsCropTypeChange))
        {
            return (model, RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId }));
        }
        return (model, null);
    }

    private (PlanViewModel, IActionResult?) BindSowingDateWhenSingle(PlanViewModel model)
    {
        model.SowingDateCurrentCounter = 1;
        for (int i = 0; i < model.Crops.Count; i++)
        {
            model.Crops[i].SowingDate = model.Crops[0].SowingDate;
        }
        model.SowingDateEncryptedCounter = _fieldDataProtector.Protect(model.SowingDateCurrentCounter.ToString());
        _cropLogic.SetCropToSession(model);
        if (model.CropGroupId == (int)NMP.Commons.Enums.CropGroup.Grass)
        {
            if (model.IsCheckAnswer && !model.IsCropGroupChange && !model.IsAnyChangeInField && !model.IsCurrentSwardChange && !model.IsPermanentSwardChange)
            {
                return (model, RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId }));
            }
            return (model, RedirectToAction(_swardType, new { sessionId = model.SessionId }));
        }
        if (model.IsCheckAnswer && (!model.IsAnyChangeInField) && (!model.IsCropGroupChange) && (!model.IsCropTypeChange))
        {
            _cropLogic.SetCropToSession(model);
            return (model, RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId }));
        }

        return (model, RedirectToAction(_yieldQuestion, new { sessionId = model.SessionId }));
    }
    private async Task<PlanViewModel> ValidateSowingDatePost(PlanViewModel model)
    {
        ValidateDateFormatErrors(model);
        ValidateRequiredDate(model);
        await ValidateDateRangeRules(model);
        ValidateCropSpecificRules(model);

        return model;
    }
    private void ValidateDateFormatErrors(PlanViewModel model)
    {
        var key = GetCropKey(model);

        if (!ModelState.IsValid && ModelState.ContainsKey(key))
        {
            var entry = ModelState[key];
            var error = entry?.Errors.FirstOrDefault()?.ErrorMessage;

            if (error != null && IsDateFormatError(error))
            {
                entry.Errors.Clear();
                entry.Errors.Add(Resource.MsgTheDateMustInclude);
            }
        }
    }
    private static bool IsDateFormatError(string error)
    {
        string[] patterns = CommonHelpers.DatePattern();
        return patterns.Any(p => error.Equals(string.Format(p, _sowingDate)));
    }
    private void ValidateRequiredDate(PlanViewModel model)
    {
        if (model.Crops[model.SowingDateCurrentCounter].SowingDate == null)
        {
            ModelState.AddModelError(GetCropKey(model), Resource.MsgEnterADateBeforeContinuing);
        }
    }
    private async Task ValidateDateRangeRules(PlanViewModel model)
    {
        bool isPerennial = await _cropLogic.FetchIsPerennialByCropTypeId(model.CropTypeID.Value);

        var date = model.Crops[model.SowingDateCurrentCounter].SowingDate;
        var year = model.Year.Value;

        DateTime maxDate = new DateTime(year, 12, 31, 00, 00, 00, DateTimeKind.Unspecified);

        if (date > maxDate)
        {
            ModelState.AddModelError(GetCropKey(model),
                string.Format(Resource.MsgPlantingDateAfterHarvestYear, year, maxDate.ToString("dd MMMM yyyy")));
        }

        if (!isPerennial)
        {
            DateTime minDate = new DateTime(year - 1, 01, 01, 00, 00, 00, DateTimeKind.Unspecified);


            if (date < minDate)
            {
                ModelState.AddModelError(GetCropKey(model),
                    string.Format(Resource.MsgPlantingDateBeforeHarvestYear, year, minDate.ToString("dd MMMM yyyy")));
            }
        }
    }
    private void ValidateCropSpecificRules(PlanViewModel model)
    {
        var cropType = model.CropTypeID;

        bool isWinterCrop =
            cropType == (int)NMP.Commons.Enums.CropTypes.WinterWheat ||
            cropType == (int)NMP.Commons.Enums.CropTypes.WinterTriticale ||
            cropType == (int)NMP.Commons.Enums.CropTypes.ForageWinterTriticale ||
            cropType == (int)NMP.Commons.Enums.CropTypes.WholecropWinterWheat;

        var date = model.Crops[model.SowingDateCurrentCounter].SowingDate;

        if (isWinterCrop && date != null && date.Value.Month is >= 2 and <= 6)
        {
            ModelState.AddModelError(GetCropKey(model),
                string.Format(Resource.MsgForSowingDate, model.CropType));
        }
    }
    private static string GetCropKey(PlanViewModel model)
    {
        return $"Crops[{model.SowingDateCurrentCounter}].SowingDate";
    }
    [HttpGet]
    public async Task<IActionResult> YieldQuestion(Guid? sessionId)
    {
        _logger.LogTrace("Crop Controller : YieldQuestion() action called");
        PlanViewModel? model = _cropLogic.GetCropFromSession(sessionId);
        if (model == null)
        {
            _logger.LogError("Crop Controller : Session not found in YieldQuestion() action");
            return RedirectToDashboard();
        }
        BindNMPTFarmIdAndNameForNavigation(model);
        try
        {
            decimal defaultYield = await _cropLogic.FetchCropTypeDefaultYieldByCropTypeId(model.CropTypeID ?? 0, model.CountryId == (int)NMP.Commons.Enums.FarmCountry.Scotland);
            ViewBag.DefaultYield = defaultYield;
            if (model.IsQuestionChange)
            {
                model.IsQuestionChange = false;
                _cropLogic.SetCropToSession(model);
            }
        }
        catch (Exception ex)
        {
            TempData[_sowingDateError] = ex.Message;
            return RedirectToAction(_sowingDate, new { q = model.SowingDateEncryptedCounter, sessionId = model.SessionId });
        }
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> YieldQuestion(PlanViewModel model)
    {
        _logger.LogTrace("Crop Controller : YieldQuestion() post action called");
        if (model.YieldQuestion == null)
        {
            ModelState.AddModelError(_yieldQuestion, Resource.MsgSelectAnOptionBeforeContinuing);
        }
        BindNMPTFarmIdAndNameForNavigation(model);
        if (!ModelState.IsValid)
        {
            decimal defaultYield = await _cropLogic.FetchCropTypeDefaultYieldByCropTypeId(model.CropTypeID ?? 0, model.CountryId == (int)NMP.Commons.Enums.FarmCountry.Scotland);
            ViewBag.DefaultYield = defaultYield;
            return View(model);
        }
        try
        {
            if (model.IsCheckAnswer)
            {
                PlanViewModel planViewModel = _cropLogic.GetCropFromSession(model.SessionId);
                if (planViewModel == null)
                {
                    _logger.LogError("Crop Controller : Session not found in YieldQuestion() post action");
                    return RedirectToDashboard();
                }

                if (planViewModel.YieldQuestion == model.YieldQuestion && (!model.IsAnyChangeInField) && (!model.IsCropGroupChange) && (!model.IsCropTypeChange))
                {
                    return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
                }
                else
                {
                    model.IsQuestionChange = true;
                    model.YieldCurrentCounter = 0;
                }
            }

            decimal defaultYield = await _cropLogic.FetchCropTypeDefaultYieldByCropTypeId(model.CropTypeID ?? 0, model.CountryId == (int)NMP.Commons.Enums.FarmCountry.Scotland);
            ViewBag.DefaultYield = defaultYield;
            if (defaultYield == 0 && model.YieldQuestion == (int)NMP.Commons.Enums.YieldQuestion.NoDoNotEnterAYield)
            {
                model.Yield = null;
                if (model.Crops != null && model.Crops.Any(x => x.Yield != null))
                {
                    model.Crops.ForEach(c => c.Yield = null);
                }
                _cropLogic.SetCropToSession(model);
                return RedirectToAction(_cropInfoOne, new { sessionId = model.SessionId });
            }
            _cropLogic.SetCropToSession(model);
            return RedirectToAction(_yield, new { sessionId = model.SessionId });
        }
        catch (Exception ex)
        {
            TempData["YieldQuestionError"] = ex.Message;
            return View(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Yield(string q, Guid? sessionId)
    {
        _logger.LogTrace("Crop Controller : Yield({0}) action called", q);
        PlanViewModel? model = _cropLogic.GetCropFromSession(sessionId);
        if (model == null)
        {
            _logger.LogError("Crop Controller : Session not found in Yield() action");
            return RedirectToDashboard();
        }
        BindNMPTFarmIdAndNameForNavigation(model);

        try
        {
            bool hasCrops = model.Crops != null && model.Crops.Count > 0;
            decimal defaultYieldForCropType = await _cropLogic.FetchCropTypeDefaultYieldByCropTypeId(model.CropTypeID.Value, model.CountryId == (int)NMP.Commons.Enums.FarmCountry.Scotland);
            if (defaultYieldForCropType > 0)
            {
                ViewBag.IsYieldOptional = Resource.lblYes;
                ViewBag.DefaultYield = defaultYieldForCropType;
            }
            if (string.IsNullOrWhiteSpace(q) && hasCrops)
            {
                model = BindFieldAndYieldCounter(model);
            }
            else if (hasCrops)
            {
                return await RedirectGetYieldAction(model, defaultYieldForCropType, q);
            }
            if (model.YieldQuestion == (int)NMP.Commons.Enums.YieldQuestion.UseTheStandardFigureForAllTheseFields)
            {
                (model, var result) = BindYieldValueForStandardYield(model, defaultYieldForCropType);
                return result;
            }
        }
        catch (Exception ex)
        {
            TempData["YieldQuestionError"] = ex.Message;
            return RedirectToAction(_yieldQuestion, new { sessionId = model.SessionId });
        }
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Yield(PlanViewModel model)
    {
        _logger.LogTrace("Crop Controller : Yield() post action called");
        try
        {
            model = await ValidateYield(model);
            BindNMPTFarmIdAndNameForNavigation(model);
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (model.YieldQuestion == (int)NMP.Commons.Enums.YieldQuestion.EnterDifferentFiguresForEachField)
            {
                (model, var result) = BindYieldForDifferentFigure(model);
                if (result != null)
                {
                    return result;
                }
            }
            else if (model.YieldQuestion == (int)NMP.Commons.Enums.YieldQuestion.EnterASingleFigureForAllTheseFields)
            {
                (model, var result) = BindYieldForSingleFigure(model);
                if (result != null)
                {
                    return result;
                }
            }

            return RedirectYield(model);
        }
        catch (Exception ex)
        {
            TempData["ErrorOnYield"] = ex.Message;
            return RedirectToAction(_yield, new { q = model.YieldEncryptedCounter, sessionId = model.SessionId });
        }
    }

    private IActionResult RedirectYield(PlanViewModel model)
    {
        if (model.YieldCurrentCounter == model.Crops.Count)
        {
            return RedirectYieldAction(model);
        }
        else
        {
            return View(model);
        }
    }
    private (PlanViewModel, IActionResult?) BindYieldForDifferentFigure(PlanViewModel model)
    {
        for (int i = 0; i < model.Crops.Count; i++)
        {
            if (model.FieldID == model.Crops[i].FieldID.Value)
            {
                model.YieldCurrentCounter++;
                if (i + 1 < model.Crops.Count)
                {
                    model.FieldID = model.Crops[i + 1].FieldID.Value;
                }
                break;
            }
        }

        model.YieldEncryptedCounter = _fieldDataProtector.Protect(model.YieldCurrentCounter.ToString());
        _cropLogic.SetCropToSession(model);
        if (model.IsCheckAnswer && (!model.IsAnyChangeInField) && (!model.IsQuestionChange) && (!model.IsCropGroupChange) && (!model.IsCropTypeChange))
        {
            return (model, RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId }));
        }
        return (model, null);
    }
    private (PlanViewModel, IActionResult?) BindYieldForSingleFigure(PlanViewModel model)
    {
        model.YieldCurrentCounter = 1;
        for (int i = 0; i < model.Crops.Count; i++)
        {
            model.Crops[i].Yield = model.Crops[0].Yield;
        }
        model.YieldEncryptedCounter = _fieldDataProtector.Protect(model.YieldCurrentCounter.ToString());
        _cropLogic.SetCropToSession(model);
        return (model, RedirectYieldAction(model));
    }
    private async Task<PlanViewModel> ValidateYield(PlanViewModel model)
    {
        decimal defaultYield = await _cropLogic.FetchCropTypeDefaultYieldByCropTypeId(model.CropTypeID.Value, model.CountryId == (int)NMP.Commons.Enums.FarmCountry.Scotland);
        if (defaultYield == 0 && model.Crops[model.YieldCurrentCounter].Yield == null)
        {

            ModelState.AddModelError(_cropPrefix + model.YieldCurrentCounter + _yieldPrefix, string.Format(Resource.MsgEnterExpectedYieldforCropinField, model.CropType, model.FieldName));

        }
        if (model.Crops[model.YieldCurrentCounter].Yield != null)
        {
            if (model.Crops[model.YieldCurrentCounter].Yield > Convert.ToInt32(Resource.lblFiveDigit))
            {
                ModelState.AddModelError(_cropPrefix + model.YieldCurrentCounter + _yieldPrefix, Resource.MsgEnterAValueOfNoMoreThan5Digits);
            }
            if (model.Crops[model.YieldCurrentCounter].Yield < 0)
            {
                ModelState.AddModelError(_cropPrefix + model.YieldCurrentCounter + _yieldPrefix, string.Format(Resource.lblEnterAPositiveValueOfPropertyName, Resource.lblYield));
            }
        }

        if (defaultYield > 0)
        {
            ViewBag.IsYieldOptional = Resource.lblYes;
        }
        return model;
    }
    private PlanViewModel BindFieldAndYieldCounter(PlanViewModel model)
    {

        model.YieldEncryptedCounter = _fieldDataProtector.Protect(model.YieldCurrentCounter.ToString());
        if (model.YieldCurrentCounter == 0)
        {
            model.FieldID = model.Crops[0].FieldID.Value;
        }
        _cropLogic.SetCropToSession(model);

        return model;
    }
    private (PlanViewModel, IActionResult) BindYieldValueForStandardYield(PlanViewModel model, decimal defaultYieldForCropType)
    {
        model.YieldCurrentCounter = 1;
        for (int i = 0; i < model.Crops.Count; i++)
        {
            model.Crops[i].Yield = defaultYieldForCropType;
        }
        _cropLogic.SetCropToSession(model);
        return (model, RedirectYieldAction(model));
    }
    private async Task<IActionResult> RedirectGetYieldAction(PlanViewModel model, decimal defaultYieldForCropType, string q)
    {
        int itemCount = Convert.ToInt32(_fieldDataProtector.Unprotect(q));
        int index = itemCount - 1;//index of list
        if (itemCount == 0)
        {
            model.YieldCurrentCounter = 0;
            model.YieldEncryptedCounter = string.Empty;
            _cropLogic.SetCropToSession(model);
            return RedirectToAction(_yieldQuestion, new { sessionId = model.SessionId });
        }

        model.FieldID = model.Crops[index].FieldID.Value;
        model.FieldName = (await _fieldLogic.FetchFieldByFieldId(model.Crops[index].FieldID.Value)).Name;
        model.YieldCurrentCounter = index;
        model.YieldEncryptedCounter = _fieldDataProtector.Protect(model.YieldCurrentCounter.ToString());
        if (defaultYieldForCropType > 0)
        {
            ViewBag.DefaultYield = defaultYieldForCropType;
        }
        _cropLogic.SetCropToSession(model);
        return View(model);
    }

    private IActionResult RedirectYieldAction(PlanViewModel model)
    {
        if (model.CropGroupId == (int)NMP.Commons.Enums.CropGroup.Other || (model.IsCheckAnswer))
        {
            if (model.IsAnyChangeInField && (!model.IsCropGroupChange) && (!model.IsCropTypeChange))
            {
                model.IsAnyChangeInField = false;
            }
            _cropLogic.SetCropToSession(model);
            return model.IsCropTypeChange
           ? RedirectToAction(_cropInfoOne, new { sessionId = model.SessionId })
           : RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
        }

        return RedirectToAction(_cropInfoOne, new { sessionId = model.SessionId });

    }
    [HttpGet]
    public async Task<IActionResult> CropInfoOne(Guid? sessionId)
    {
        _logger.LogTrace("Crop Controller : CropInfoOne() action called");
        PlanViewModel? model = _cropLogic.GetCropFromSession(sessionId);
        try
        {
            if (model == null)
            {
                _logger.LogError("Crop Controller : Session not found in CropInfoOne() action");
                return RedirectToDashboard();
            }
            BindNMPTFarmIdAndNameForNavigation(model);

            List<CropInfoOneResponse> cropInfoOneList = await GetCropInfoOneList(model);
            await PopulateCropInfoOneViewData(model, cropInfoOneList);
            if (cropInfoOneList != null && cropInfoOneList.Any(x => x.CropInfo1Name == Resource.lblNone))
            {
                model.CropInfo1Name = cropInfoOneList
                .FirstOrDefault(x => x.CropInfo1Name == Resource.lblNone)
                ?.CropInfo1Name;
                model.CropInfo1 = cropInfoOneList
                .FirstOrDefault(x => x.CropInfo1Name == Resource.lblNone)?.CropInfo1Id;

                model.Crops.ForEach(c => c.CropInfo1 = model.CropInfo1);


                _cropLogic.SetCropToSession(model);
                if (model.CropGroupId == (int)NMP.Commons.Enums.CropGroup.Cereals)
                {
                    return RedirectToAction(_cropInfoTwoActionName, new { sessionId = model.SessionId });
                }
                else
                {
                    model.IsCropTypeChange = false;
                    model.IsCropGroupChange = false;
                    model.CropInfo2 = null;
                    model.CropInfo2Name = null;
                    _cropLogic.SetCropToSession(model);
                    IActionResult? redirectResult = await HandlePreviousGrassManagementRedirect(model);
                    if (redirectResult != null)
                    {
                        return redirectResult;
                    }
                    return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Crop Controller : Exception in CropInfoOne() action: {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["ErrorOnYield"] = ex.Message;
            return RedirectToAction(_yield, new { sessionId = model.SessionId });
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CropInfoOne(PlanViewModel model)
    {
        _logger.LogTrace("Crop Controller : CropInfoOne() post action called");

        try
        {
            if (model.CropInfo1 == null)
            {
                ModelState.AddModelError(
                    "CropInfo1",
                    Resource.MsgSelectAnOptionBeforeContinuing);
            }
            List<CropInfoOneResponse> cropInfoOneList = await GetCropInfoOneList(model);


            BindNMPTFarmIdAndNameForNavigation(model);
            if (!ModelState.IsValid)
            {
                await PopulateCropInfoOneViewData(model, cropInfoOneList);
                return View(model);
            }

            model = SetCropInfoOne(model, cropInfoOneList);

            _cropLogic.SetCropToSession(model);
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Crop Controller : Exception in CropInfoOne() post action : {Message}, {StackTrace}",
                ex.Message, ex.StackTrace);
            TempData["CropInfoOneError"] = ex.Message;
            return RedirectToAction(_cropInfoOne, new { sessionId = model.SessionId });
        }

        return await GetNextAction(model);
    }


    private async Task PopulateCropInfoOneViewData(
        PlanViewModel model,
        List<CropInfoOneResponse> cropInfoOneList)
    {
        string? question =
            await _cropLogic.FetchCropInfoOneQuestionByCropTypeId(
                model.CropTypeID ?? 0, model.FarmRB209CountryID ?? 1);

        if (!string.IsNullOrWhiteSpace(question))
        {
            ViewBag.CropInfoOneQuestion =
                (model.CropTypeID == (int)NMP.Commons.Enums.CropTypes.BulbOnions ||
                 model.CropTypeID == (int)NMP.Commons.Enums.CropTypes.SaladOnions)
                    ? string.Format(question, model.CropType)
                    : question;
        }

        ViewBag.CropInfoOneList =
            cropInfoOneList.OrderBy(c => c.CountryId);
    }

    private static PlanViewModel SetCropInfoOne(
        PlanViewModel model,
        List<CropInfoOneResponse> cropInfoOneList)
    {
        model.CropInfo1Name = cropInfoOneList
            .FirstOrDefault(x => x.CropInfo1Id == model.CropInfo1)
            ?.CropInfo1Name;

        model.Crops.ForEach(c => c.CropInfo1 = model.CropInfo1);
        return model;
    }

    private async Task<IActionResult> GetNextAction(PlanViewModel model)
    {
        if (model.IsCheckAnswer &&
            !model.IsCropGroupChange &&
            !model.IsCropTypeChange)
        {
            return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
        }

        if (model.CropGroupId ==
            (int)NMP.Commons.Enums.CropGroup.Cereals)
        {
            return RedirectToAction(_cropInfoTwoActionName, new { sessionId = model.SessionId });
        }

        ResetCropInfoTwo(model);
        IActionResult? redirectResult = await HandlePreviousGrassManagementRedirect(model);
        if (redirectResult != null)
        {
            return redirectResult;
        }

        return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
    }

    private async Task<(bool flowControl, IActionResult value)> CheckPreviousGrassManagementRedirect(PlanViewModel model)
    {
        Error? error = null;
        (List<GrassInPrevOrArableInNextYearResponse>? gassInPrevOrArableInNextYearList, error) = await _cropLogic.CheckIsGrassInPrevOrArableInNextYearAsync(model.Crops, model.Year ?? 0);
        if (string.IsNullOrWhiteSpace(error?.Message) && gassInPrevOrArableInNextYearList != null)
        {
            (bool flowControl, (bool flowControl, IActionResult value) value) = CheckRedirection(model, gassInPrevOrArableInNextYearList);
            if (!flowControl)
            {
                return value;
            }
        }

        return (flowControl: true, value: null);
    }

    private (bool flowControl, (bool flowControl, IActionResult value) value) CheckRedirection(PlanViewModel model, List<GrassInPrevOrArableInNextYearResponse> gassInPrevOrArableInNextYearList)
    {
        if (model.CropGroupId != (int)NMP.Commons.Enums.CropGroup.Grass)
        {
            if (gassInPrevOrArableInNextYearList.Any(x => x.IsGrassInPrevYear == true))
            {
                return (flowControl: false, value: (flowControl: false, value: RedirectToAction(_previousGrassManagement, new { sessionId = model.SessionId })));
            }
        }
        else
        {
            if (gassInPrevOrArableInNextYearList.Any(x => x.IsArableInNextYear == true))
            {
                if (!string.IsNullOrWhiteSpace(model.EncryptedIsCropUpdate) && model.IsCropGroupChange)
                {
                    return (flowControl: false, value: (flowControl: false, value: RedirectToAction(_previousGrassManagement, new { sessionId = model.SessionId })));
                }
                if (string.IsNullOrWhiteSpace(model.EncryptedIsCropUpdate))
                {
                    return (flowControl: false, value: (flowControl: false, value: RedirectToAction(_previousGrassManagement, new { sessionId = model.SessionId })));
                }
            }
        }

        return (flowControl: true, value: default);
    }

    private void ResetCropInfoTwo(PlanViewModel model)
    {
        model.IsCropTypeChange = false;
        model.IsCropGroupChange = false;
        model.CropInfo2 = null;
        model.CropInfo2Name = null;

        _cropLogic.SetCropToSession(model);
    }



    [HttpGet]
    public async Task<IActionResult> CropInfoTwo(Guid? sessionId)
    {
        _logger.LogTrace("Crop Controller : CropInfoTwo() action called");
        PlanViewModel? model = _cropLogic.GetCropFromSession(sessionId);
        try
        {
            if (model == null)
            {
                _logger.LogError("Crop Controller : Session not found in CropInfoTwo() action");
                return RedirectToDashboard();
            }
            BindNMPTFarmIdAndNameForNavigation(model);

            List<CropInfoTwoResponse> cropInfoTwoList = await GetFilteredCropInfoTwoList(model);
            ViewBag.CropInfoTwoList = cropInfoTwoList.OrderBy(c => c.CropInfo2);
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Crop Controller : Exception in CropInfoTwo() action : {Message} : {StackTrace}", ex.Message, ex.StackTrace);
            TempData["CropInfoOneError"] = ex.Message;
            return RedirectToAction(_cropInfoOne, new { sessionId = sessionId });
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CropInfoTwo(PlanViewModel model)
    {
        _logger.LogTrace("Crop Controller : CropInfoTwo() post action called");
        try
        {
            if (model.CropInfo2 == null)
            {
                ModelState.AddModelError("CropInfo2", Resource.MsgSelectAnOptionBeforeContinuing);
            }
            BindNMPTFarmIdAndNameForNavigation(model);
            List<CropInfoTwoResponse> cropInfoTwoList = await GetFilteredCropInfoTwoList(model);
            if (!ModelState.IsValid)
            {
                ViewBag.CropInfoTwoList = cropInfoTwoList.OrderBy(c => c.CropInfo2);
                return View(model);
            }
            var cropInfoTwoListItem = cropInfoTwoList.FirstOrDefault(x => x.CropInfo2Id == model.CropInfo2);
            model.CropInfo2Name = cropInfoTwoListItem?.CropInfo2;
            for (int i = 0; i < model.Crops?.Count; i++)
            {
                model.Crops[i].CropInfo2 = model.CropInfo2;
            }
            model.IsCropTypeChange = false;
            model.IsCropGroupChange = false;

            _cropLogic.SetCropToSession(model);
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Crop Controller : Exception in CropInfoTwo() post action : {Message} : {StackTrace}", ex.Message, ex.StackTrace);
            TempData["CropInfoTwoError"] = ex.Message;
            return RedirectToAction(_cropInfoTwoActionName, new { sessionId = model.SessionId });
        }
        IActionResult? redirectResult = await HandlePreviousGrassManagementRedirect(model);
        if (redirectResult != null)
        {
            return redirectResult;
        }
        return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
    }

    private async Task<List<CropInfoTwoResponse>> GetFilteredCropInfoTwoList(PlanViewModel model)
    {
        List<CropInfoTwoResponse> cropInfoTwoResponse = await _cropLogic.FetchCropInfoTwoByCropTypeId();
        if (model.FarmRB209CountryID.HasValue)
        {
            cropInfoTwoResponse = cropInfoTwoResponse.Where(x => x.CountryId == model.FarmRB209CountryID || x.CountryId == (int)NMP.Commons.Enums.RB209Country.All).ToList();
        }
        return cropInfoTwoResponse;
    }


    [HttpGet]
    public async Task<IActionResult> CheckAnswer(string? q, string? r, string? t, string? u, string? v, string? w, Guid? sessionId)
    {
        _logger.LogTrace("Crop Controller : CheckAnswer() action called");
        PlanViewModel model = new PlanViewModel();
        bool hasEncryptedParams = HasAllEncryptedParams(q, r, t, u);
        try
        {
            if (hasEncryptedParams)
            {

                await BindModelFromEncryptedParamsForCheckAnswer(q, r, t, u, v, w, model);
                BindNMPTFarmIdAndNameForNavigation(model);
            }
            else
            {
                model = _cropLogic.GetCropFromSession(sessionId);

                if (model == null)
                {
                    _logger.LogError("Crop Controller : Session not found in CheckAnswer() action");
                    return RedirectToDashboard();
                }
                BindNMPTFarmIdAndNameForNavigation(model);
            }

            if (model.FarmRB209CountryID == (int)NMP.Commons.Enums.FarmCountry.Scotland)
            {
                ViewBag.PreviousGrassManagementFields = await GetPreviousGrassManagementFieldIdsAsync(model);
            }

            model.IsCurrentSwardChange = false;
            model.IsPermanentSwardChange = false;
            model.IsPotentialCutChange = false;
            model.IsSwardManagementChange = false;
            model.IsGrassClassChange = false;
            int farmID = Convert.ToInt32(_farmDataProtector.Unprotect(model.EncryptedFarmId));

            //fetch all fields
            List<Field> allFieldList = await _fieldLogic.FetchFieldsByFarmId(farmID);
            (List<HarvestYearPlanResponse>? harvestYearPlanResponse, List<HarvestYearPlanResponse> cropPlanForFirstCropFilter) =
                await FetchFilteredHarvestYearPlansForCheckAnswer(q, r, model, allFieldList, farmID);

            List<Field> fieldList = GetFieldListForCheckAnswer(model, allFieldList);
            (model, harvestYearPlanResponse) = await BindEncryptedPropertiesAndViewBegForCheckAnswer(model, harvestYearPlanResponse, allFieldList, fieldList);

            harvestYearPlanResponse = BindDataAnyChangesInField(model, harvestYearPlanResponse, allFieldList);

            await BindFarmData(model, farmID);

            //Fetch fields allowed for second crop based on first crop
            (List<int> fieldsAllowedForSecondCrop, List<int> fieldRemoveList) = await FetchAllowedFieldsForSecondCrop(cropPlanForFirstCropFilter, model.Year ?? 0, model.CropTypeID ?? 0, model, !string.IsNullOrWhiteSpace(model.EncryptedIsCropUpdate), model.Crops, model.FarmRB209CountryID ?? 3);

            if (ViewBag.FieldOptions != null)
            {
                var fieldOptions = (List<int>)ViewBag.FieldOptions;

                fieldOptions.AddRange(
                    fieldsAllowedForSecondCrop.Except(fieldOptions)
                );
                ViewBag.FieldOptions = fieldOptions;
            }
            ((List<int>)ViewBag.FieldOptions).RemoveAll(item => fieldRemoveList.Contains(item));

            (model, _) = await BindGrassProperties(model);
            BindCropGroupNameForCheckAnswer(model, harvestYearPlanResponse);

            model.IsCheckAnswer = true;

            await BindCropInfoOneQuestion(model);

            model.IsAnyChangeInField = false;

            if (hasEncryptedParams)
            {
                _cropLogic.SetCropDataBeforeUpdateToSession(model);
            }
            _cropLogic.SetCropToSession(model);

            CheckAnyChangesInSessionData(model, q, r, t, u);
        }
        catch (Exception ex)
        {
            return await RedirectToBackActionForCheckAnswer(model, ex);
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckAnswer(PlanViewModel model)
    {
        _logger.LogTrace("Crop Controller : CheckAnswer() post action called");
        try
        {
            await ValidateCropData(model);

            BindNMPTFarmIdAndNameForNavigation(model);
            if (!ModelState.IsValid)
            {
                model = await BindModelInvalidPropertiesForCheckAnswer(model, false);
                return View(_checkAnswerActionName, model);
            }


            Error? error = null;
            int userId = Convert.ToInt32(HttpContext.User.FindFirst("UserId")?.Value);

            int lastGroupNumber = await BindLastGroupName(model);

            List<CropData> cropEntries = await BindCropDataForCheckAnswer(model, lastGroupNumber, userId);
            CropDataWrapper cropDataWrapper = new CropDataWrapper
            {
                Crops = cropEntries
            };

            (bool success, error) = await _cropLogic.AddCropNutrientManagementPlan(cropDataWrapper);

            if (string.IsNullOrWhiteSpace(error?.Message) && success)
            {
                return BackActionForCopyCheckAnswer(model, success);
            }
            else
            {
                TempData[_errorCreatePlan] = Resource.MsgWeCouldNotCreateYourPlanPleaseTryAgainLater;
                return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
            }

        }
        catch (Exception ex)
        {
            TempData[_errorCreatePlan] = ex.Message;
            return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
        }
    }

    private static bool HasAllEncryptedParams(string? q, string? r, string? t, string? u)
    {
        return !string.IsNullOrWhiteSpace(q) && !string.IsNullOrWhiteSpace(r) &&
               !string.IsNullOrWhiteSpace(t) && !string.IsNullOrWhiteSpace(u);
    }

    // Mutates (and returns the same instance of) the model so that a failure part-way
    // through still leaves the caller with the partially-bound model.
    private async Task BindModelFromEncryptedParamsForCheckAnswer(string? q, string? r, string? t, string? u, string? v, string? w, PlanViewModel model)
    {
        const bool isBasePlan = false;
        const bool allSowingAreSame = true;
        DateTime? firstSowingDate = null;

        model = BindModelWithEncryptedValues(q, r, t, u, v, w, model);

        int farmID = Convert.ToInt32(_farmDataProtector.Unprotect(model.EncryptedFarmId));

        await BindFarmData(model, farmID);
        (List<HarvestYearPlanResponse>? harvestYearPlanResponse, _) =
            await _cropLogic.FetchHarvestYearPlansByFarmId(model.Year.Value, farmID);

        //retrieve the exact list of harvestYearPlanResponse for update
        (model, harvestYearPlanResponse) = await PrepareCropUpdateData(model, harvestYearPlanResponse, isBasePlan, allSowingAreSame, firstSowingDate);

        _cropLogic.RemoveHarvestYearFromSession(farmID, model.Year.Value);
        //working for scotland grass update
        await BindScotlandGrassData(model, harvestYearPlanResponse);
    }

    private async Task<List<int>> GetPreviousGrassManagementFieldIdsAsync(PlanViewModel model)
    {
        await GetPreviousGrassManagementListAsync(model);
        (List<GrassInPrevOrArableInNextYearResponse>? grassInPrevOrArableInNextYearList, Error? error) =
            await _cropLogic.CheckIsGrassInPrevOrArableInNextYearAsync(model.Crops, model.Year ?? 0);

        if (!string.IsNullOrWhiteSpace(error?.Message) || grassInPrevOrArableInNextYearList == null)
        {
            return [];
        }

        return model.Crops
            .Where(crop => grassInPrevOrArableInNextYearList.Any(x =>
                crop.FieldID == x.FieldId && IsPreviousGrassManagementRequired(x, model)))
            .Select(crop => crop.FieldID ?? 0)
            .ToList();
    }

    private static bool IsPreviousGrassManagementRequired(GrassInPrevOrArableInNextYearResponse info, PlanViewModel model)
    {
        bool isPreviousGrass = info.IsGrassInPrevYear == true;
        bool isArableNext = info.IsArableInNextYear == true;
        return (isPreviousGrass && model.CropGroupId != (int)NMP.Commons.Enums.CropGroup.Grass) || isArableNext;
    }

    private async Task<(List<HarvestYearPlanResponse>?, List<HarvestYearPlanResponse>)> FetchFilteredHarvestYearPlansForCheckAnswer(
        string? q, string? r, PlanViewModel model, List<Field> allFieldList, int farmID)
    {
        List<HarvestYearPlanResponse> cropPlanForFirstCropFilter = new List<HarvestYearPlanResponse>();
        (List<HarvestYearPlanResponse>? harvestYearPlanResponse, _) =
            await _cropLogic.FetchHarvestYearPlansByFarmId(model.Year.Value, farmID);
        if (harvestYearPlanResponse.Count > 0)
        {
            (harvestYearPlanResponse, cropPlanForFirstCropFilter) =
                await FilterPlanListForCheckAnswer(q, r, model, harvestYearPlanResponse, allFieldList);
        }
        return (harvestYearPlanResponse, cropPlanForFirstCropFilter);
    }

    private static List<Field> GetFieldListForCheckAnswer(PlanViewModel model, List<Field> allFieldList)
    {
        List<Field> fieldList = [.. allFieldList];
        if (!string.IsNullOrWhiteSpace(model.EncryptedIsCropUpdate))
        {
            var cropFieldIds = model.Crops.Select(c => c.FieldID).Distinct();
            fieldList = fieldList.Where(x => cropFieldIds.Contains(x.ID)).ToList();
        }
        return fieldList;
    }


    private async Task BindScotlandGrassData(PlanViewModel model, List<HarvestYearPlanResponse>? harvestYearPlanResponse)
    {
        if (!IsScotlandGrass(model))
        {
            return;
        }

        int counter = 1;
        foreach (var crop in harvestYearPlanResponse)
        {
            if (crop.CropTypeID != (int)NMP.Commons.Enums.CropTypes.Grass)
            {
                continue;
            }

            model.IsPermanentSward = crop.IsPermanentSward;

            var fieldYield = await BuildFreshWeightYieldForField(crop);

            model.FreshWeightYieldsPerField ??= new List<FreshWeightYieldForFieldViewModel>();
            model.FreshWeightYieldsPerField.Add(fieldYield);

            SetFreshWeightCounters(model, counter);
            counter++;
        }
    }

    private static bool IsScotlandGrass(PlanViewModel model)
    {
        return model.FarmRB209CountryID == (int)NMP.Commons.Enums.FarmCountry.Scotland
            && model.CropGroupId == (int)NMP.Commons.Enums.CropGroup.Grass;
    }

    private async Task<FreshWeightYieldForFieldViewModel> BuildFreshWeightYieldForField(HarvestYearPlanResponse crop)
    {
        (List<ManagementPeriod> managementPeriodList, _) =
            await _cropLogic.FetchManagementperiodByCropId(crop.CropID, false);

        var fieldYield = new FreshWeightYieldForFieldViewModel
        {
            FieldId = crop.FieldID,
            FieldName = crop.FieldName,
            IsFreshWeightYieldsDefault = crop.IsDefaultFreshWeightYield,
            FreshWeightYields = new List<FreshWeightYieldViewModel>()
        };

        (DefoliationSequenceResponse defoliationSequenceResponse, _) =
            await _cropLogic.FetchDefoliationSequencesById(crop.DefoliationSequenceID.Value);

        for (int i = 0; i < managementPeriodList.Count; i++)
        {
            fieldYield.FreshWeightYields.Add(new FreshWeightYieldViewModel
            {
                Position = managementPeriodList[i].Defoliation,
                Yield = Convert.ToInt32(managementPeriodList[i].Yield),
                DefoliationName = GetDefoliationName(i),
                DefoliationSequenceName = GetCutOrGrazingName(defoliationSequenceResponse.DefoliationSequence[i])
            });
        }

        return fieldYield;
    }

    private static string GetDefoliationName(int index)
    {
        return index switch
        {
            0 => "One",
            1 => "Two",
            2 => "Three",
            3 => "Four",
            4 => "Five",
            5 => "Six",
            6 => "Seven",
            7 => "Eight",
            8 => "Nine",
            9 => "Ten",
            _ => (index + 1).ToString()
        };
    }

    private static string GetCutOrGrazingName(char sequence)
    {
        return sequence switch
        {
            'E' => "Establishment",
            'G' => "Grazing",
            'S' => "Silage",
            'H' => "Hay",
            _ => string.Empty
        };
    }

    private void SetFreshWeightCounters(PlanViewModel model, int counter)
    {
        model.FreshWeightDefaultCounter = counter;
        model.FreshWeightManualCounter = counter;
        model.FreshWeightDefaultEncryptedCounter = _fieldDataProtector.Protect(counter.ToString());
        model.FreshWeightManualEncryptedCounter = _fieldDataProtector.Protect(counter.ToString());
    }


    private void BindCropGroupNameForCheckAnswer(PlanViewModel model, List<HarvestYearPlanResponse>? harvestYearPlanResponse)
    {
        bool isBasePlan = false;
        if (!string.IsNullOrWhiteSpace(model.EncryptedIsCropUpdate))
        {
            for (int i = 0; i < model.Crops.Count; i++)
            {
                if (model.Crops[i].IsBasePlan)
                {
                    isBasePlan = true;
                }

                if (harvestYearPlanResponse.Count > 0)
                {
                    List<string> fieldIds = harvestYearPlanResponse.Select(x => x.FieldID.ToString()).ToList();
                    if (fieldIds.Any(fieldId => model.FieldList.Contains(fieldId)) && string.IsNullOrWhiteSpace(model.CropGroupName))
                    {

                        model.CropGroupName = model.PreviousCropGroupName;
                        model.Crops[i].CropGroupName = model.PreviousCropGroupName;

                    }
                }
            }
        }
        if (isBasePlan)
        {
            ViewBag.IsBasePlan = isBasePlan;
        }

    }

    private async Task<(PlanViewModel, List<HarvestYearPlanResponse>?)> PrepareCropUpdateData(PlanViewModel model, List<HarvestYearPlanResponse>? harvestYearPlanResponse, bool isBasePlan, bool allSowingAreSame, DateTime? firstSowingDate)
    {
        if (harvestYearPlanResponse.Count > 0)
        {
            harvestYearPlanResponse = harvestYearPlanResponse.Where(x => x.CropTypeName == model.CropType && x.CropGroupName == model.CropGroupName).ToList();
            if (harvestYearPlanResponse.Count > 0)
            {
                if (model.CropOrder != null)
                {
                    harvestYearPlanResponse = harvestYearPlanResponse.Where(x => x.FieldID == model.FieldID && x.CropOrder == model.CropOrder).ToList();
                }
                model.Crops = new List<Crop>();
                model.FieldList = new List<string>();
                int counter = 1;
                decimal defaultYield = await _cropLogic.FetchCropTypeDefaultYieldByCropTypeId(harvestYearPlanResponse[0].CropTypeID, model.CountryId == (int)NMP.Commons.Enums.FarmCountry.Scotland);
                List<decimal?> yields = new List<decimal?>();
                (isBasePlan, allSowingAreSame, firstSowingDate, counter) = await populateCropUpdateData(model, harvestYearPlanResponse, isBasePlan, allSowingAreSame, firstSowingDate, counter, yields);


                model = BindSowingQuestionForCheckAnswer(model, harvestYearPlanResponse, allSowingAreSame);
                model.CropTypeID = harvestYearPlanResponse[0].CropTypeID;
                model = await BindUpdateCropData(model, harvestYearPlanResponse, defaultYield, yields);
            }
            model.EncryptedHarvestYear = _farmDataProtector.Protect(model.Year.ToString());
            model.EncryptedIsCropUpdate = _cropDataProtector.Protect(Resource.lblTrue);
        }

        return (model, harvestYearPlanResponse);
    }

    private async Task<(List<HarvestYearPlanResponse>? harvestYearPlanResponse, List<HarvestYearPlanResponse> cropPlanForFirstCropFilter)> FilterPlanListForCheckAnswer(string? q, string? r, PlanViewModel model, List<HarvestYearPlanResponse>? harvestYearPlanResponse, List<Field> allFieldList)
    {
        List<HarvestYearPlanResponse> cropPlanForFirstCropFilter = harvestYearPlanResponse
                            .Where(x => (x.IsBasePlan != null && (!x.IsBasePlan.Value))
                            ).ToList();
        bool isAllConditionAreValid = (!string.IsNullOrWhiteSpace(model.EncryptedIsCropUpdate) && (!model.IsFieldToBeRemoved.HasValue || (model.IsFieldToBeRemoved.HasValue && !model.IsFieldToBeRemoved.Value))
                        && string.IsNullOrWhiteSpace(q) && string.IsNullOrWhiteSpace(r) && string.IsNullOrWhiteSpace(model.EncryptedFieldId));
        if (isAllConditionAreValid)
        {
            //filter the plan list based on the crop group
            harvestYearPlanResponse = harvestYearPlanResponse.Where(x => x.CropGroupName == model.PreviousCropGroupName).ToList();
            if (harvestYearPlanResponse.Any())
            {
                //Get the fields that we unchecked.
                List<HarvestYearPlanResponse> removableFields = harvestYearPlanResponse.Where(f => !model.FieldList.Contains(f.FieldID.ToString())).ToList();

                //Remove the fields that already have a plan from the field list.
                var fieldIdsToRemove = harvestYearPlanResponse
                    .Select(x => x.FieldID)
                    .ToList();
                List<Field> newlyAddedFields = allFieldList.Where(field => !fieldIdsToRemove.Contains(field.ID.Value)).ToList();
                RemoveNewlyAddedFields(model, newlyAddedFields);

                await AddedNewFieldInList(model, allFieldList, removableFields);
            }
        }

        return (harvestYearPlanResponse, cropPlanForFirstCropFilter);
    }

    private async Task<IActionResult> RedirectToBackActionForCheckAnswer(PlanViewModel model, Exception ex)
    {
        string action = string.Empty;
        if (!string.IsNullOrWhiteSpace(model.EncryptedIsCropUpdate) && model.IsComingFromRecommendation == null)
        {
            TempData[_errorOnHarvestYearOverview] = ex.Message;
            model.EncryptedHarvestYear = _farmDataProtector.Protect(model.Year.ToString());
            return RedirectToAction(_harvestYearOverviewActionName, new
            {
                id = model.EncryptedFarmId,
                year = model.EncryptedHarvestYear,
                sessionId = model.SessionId
            });
        }
        else if ((!string.IsNullOrWhiteSpace(model.EncryptedIsCropUpdate)) && (model.IsComingFromRecommendation != null && model.IsComingFromRecommendation.Value))
        {
            TempData["NutrientRecommendationsError"] = ex.Message;
            model.EncryptedHarvestYear = _farmDataProtector.Protect(model.Year.ToString());
            return RedirectToAction(_recommendationsActionName, new
            {
                q = model.EncryptedFarmId,
                r = model.EncryptedFieldId,
                s = model.EncryptedHarvestYear,
                sessionId = model.SessionId
            });
        }
        action = await BindActionForBackCheckAnswer(model);

        return RedirectToAction(action, new { q = model.YieldEncryptedCounter, sessionId = model.SessionId });
    }

    private void CheckAnyChangesInSessionData(PlanViewModel model, string? q, string? r, string? t, string? u)
    {
        if (!string.IsNullOrWhiteSpace(q) && !string.IsNullOrWhiteSpace(r) && !string.IsNullOrWhiteSpace(t) && !string.IsNullOrWhiteSpace(u))
        {
            _cropLogic.SetCropToSession(model);
        }
        var previousModel = HttpContext.Session.GetObjectFromJson<PlanViewModel>(_cropDataBeforeUpdateSessionKey);

        bool isDataChanged = false;

        if (previousModel != null)
        {
            string oldJson = JsonConvert.SerializeObject(previousModel);
            string newJson = JsonConvert.SerializeObject(model);

            isDataChanged = !string.Equals(oldJson, newJson, StringComparison.Ordinal);
        }
        ViewBag.IsDataChange = isDataChanged;
    }

    private async Task BindCropInfoOneQuestion(PlanViewModel model)
    {
        bool isCropInfoOneQuestionRequired = (model.CropTypeID != null && model.CropGroupId != (int)NMP.Commons.Enums.CropGroup.Other && model.CropGroupId != (int)NMP.Commons.Enums.CropGroup.Grass);
        if (isCropInfoOneQuestionRequired)
        {
            bool isThisCropBulbOrSaladOnion = (model.CropTypeID == (int)NMP.Commons.Enums.CropTypes.BulbOnions || model.CropTypeID == (int)NMP.Commons.Enums.CropTypes.SaladOnions);
            string? cropInfoOneQuestion = await _cropLogic.FetchCropInfoOneQuestionByCropTypeId(model.CropTypeID ?? 0, model.FarmRB209CountryID ?? 1);
            if (!string.IsNullOrWhiteSpace(cropInfoOneQuestion))
            {
                ViewBag.CropInfoOneQuestion = isThisCropBulbOrSaladOnion ? string.Format(cropInfoOneQuestion, model.CropType) : cropInfoOneQuestion;
            }
            if (cropInfoOneQuestion == null)
            {
                List<CropInfoOneResponse> cropInfoOneResponse = await _cropLogic.FetchCropInfoOneByCropTypeId(model.CropTypeID ?? 0, model.FarmRB209CountryID);
                ViewBag.CropInfoOneList = cropInfoOneResponse.OrderBy(c => c.CropInfo1Name);

                BindCropInfoOneForCheckAnswer(model, cropInfoOneResponse);

            }
        }
    }

    private static void BindCropInfoOneForCheckAnswer(PlanViewModel model, List<CropInfoOneResponse> cropInfoOneResponse)
    {
        if (cropInfoOneResponse.Count > 0)
        {
            model.CropInfo1Name = cropInfoOneResponse.FirstOrDefault(x => x.CropInfo1Name == Resource.lblNone)?.CropInfo1Name;
            model.CropInfo1 = cropInfoOneResponse.FirstOrDefault(x => x.CropInfo1Name == Resource.lblNone)?.CropInfo1Id;

            for (int i = 0; i < model.Crops?.Count; i++)
            {
                model.Crops[i].CropInfo1 = model.CropInfo1;
            }
        }
    }

    private async Task<(PlanViewModel, List<HarvestYearPlanResponse>?)> BindEncryptedPropertiesAndViewBegForCheckAnswer(PlanViewModel model, List<HarvestYearPlanResponse>? harvestYearPlanResponse, List<Field> allFieldList, List<Field> fieldList)
    {
        if (model.CropTypeID.HasValue)
        {
            decimal defaultYieldForCropType = await _cropLogic.FetchCropTypeDefaultYieldByCropTypeId(model.CropTypeID.Value, model.CountryId == (int)NMP.Commons.Enums.FarmCountry.Scotland);
            if (defaultYieldForCropType > 0)
            {
                ViewBag.IsYieldOptional = Resource.lblYes;
                ViewBag.DefaultYield = defaultYieldForCropType;
            }
        }

        if (!string.IsNullOrWhiteSpace(model.CropGroupName))
        {
            model.EncryptedCropGroupName = _cropDataProtector.Protect(model.CropGroupName);
            ViewBag.EncryptedCropGroupName = model.EncryptedCropGroupName;
        }

        if (!string.IsNullOrWhiteSpace(model.CropType))
        {
            model.EncryptedCropType = _cropDataProtector.Protect(model.CropType);
            ViewBag.EncryptedCropTypeId = model.EncryptedCropType;
        }
        if (model.CropOrder != null && model.CropOrder > 0)
        {
            model.EncryptedCropOrder = _cropDataProtector.Protect(model.CropOrder.ToString());
        }
        model.EncryptedHarvestYear = _farmDataProtector.Protect(model.Year.ToString());
        if (!string.IsNullOrWhiteSpace(model.EncryptedIsCropUpdate) && string.IsNullOrWhiteSpace(model.EncryptedFieldId))
        {
            List<int> updatedFields = harvestYearPlanResponse
            .Where(x => x.CropGroupName == model.PreviousCropGroupName)
            .Select(x => x.FieldID)
            .ToList();

            List<Field> allFieldListForFilter = [.. allFieldList];
            if (allFieldListForFilter.Count > 0)
            {
                var fieldIdsToRemove = harvestYearPlanResponse
                    .Select(x => x.FieldID)
                    .ToList();

                allFieldListForFilter.RemoveAll(field => fieldIdsToRemove.Contains(field.ID.Value));
                updatedFields.AddRange(allFieldListForFilter.Select(x => x.ID.Value));
                ViewBag.FieldOptions = updatedFields;
            }
            else
            {
                ViewBag.FieldOptions = harvestYearPlanResponse
                    .Where(x => x.CropGroupName == model.PreviousCropGroupName)
                    .Select(x => x.FieldID)
                    .ToList();
            }

            var fieldIdsForFilter = fieldList.Where(f => f.ID.HasValue).Select(f => f.ID.Value).ToList();
            return (model, harvestYearPlanResponse.Where(x => fieldIdsForFilter.Contains(x.FieldID)).ToList());
        }
        else
        {
            ViewBag.FieldOptions = fieldList.Where(f => f.ID.HasValue).Select(f => f.ID.Value).ToList();
        }
        return (model, harvestYearPlanResponse);
    }

    private List<HarvestYearPlanResponse>? BindDataAnyChangesInField(PlanViewModel model, List<HarvestYearPlanResponse>? harvestYearPlanResponse, List<Field> allFieldList)
    {
        if (harvestYearPlanResponse.Count > 0 && string.IsNullOrWhiteSpace(model.EncryptedFieldId))
        {
            harvestYearPlanResponse = harvestYearPlanResponse.Where(x => x.CropGroupName == model.PreviousCropGroupName).ToList();
            if (harvestYearPlanResponse.Count == 1)
            {
                List<Field> allFieldListForFilter = [.. allFieldList];
                if (allFieldListForFilter.Count > 0)
                {
                    var fieldIdsToRemove = harvestYearPlanResponse
                        .Select(x => x.FieldID)
                        .ToList();

                    allFieldListForFilter.RemoveAll(field => fieldIdsToRemove.Contains(field.ID.Value));
                    if (allFieldListForFilter.Count == 0)
                    {
                        ViewBag.IsFieldChange = true;
                    }
                    else
                    {
                        ViewBag.IsFieldChange = false;
                    }
                }
                else
                {
                    ViewBag.IsFieldChange = true;
                }
            }
        }

        return harvestYearPlanResponse;
    }

    private async Task AddedNewFieldInList(PlanViewModel model, List<Field> allFieldList, List<HarvestYearPlanResponse> removableFields)
    {
        bool isThisValidConditionSatisfied = (model.Crops != null && removableFields.Any(newField => !model.Crops.Any(crop => crop.FieldID == newField.FieldID)));
        if (isThisValidConditionSatisfied)
        {
            foreach (var removableField in removableFields.Where(removableField => !model.Crops.Any(x => x.FieldID == removableField.FieldID)))
            {
                model = await AddedNewFieldInListForCheckAnswer(model, allFieldList, removableField);
            }
        }

    }

    private async Task<PlanViewModel> AddedNewFieldInListForCheckAnswer(PlanViewModel model, List<Field> allFieldList, HarvestYearPlanResponse removableField)
    {
        (Crop? crop, _) = await _cropLogic.FetchCropById(removableField.CropID);
        if (crop != null)
        {
            crop.FieldName = allFieldList.Where(x => x.ID == removableField.FieldID).Select(x => x.Name).FirstOrDefault();
            model.Crops.Add(crop);
        }
        bool isNeedToAddField = (model.FieldList != null && !model.FieldList.Contains(removableField.FieldID.ToString()));
        if (isNeedToAddField)
        {
            model.FieldList.Add(removableField.FieldID.ToString());
        }
        return model;
    }

    private static void RemoveNewlyAddedFields(PlanViewModel model, List<Field> newlyAddedFields)
    {
        if (model.Crops != null && model.Crops.Any(x => newlyAddedFields.Any(y => x.FieldID == y.ID.Value)))
        {

            var cropFieldIds = model.Crops.Select(c => c.FieldID).ToHashSet();

            foreach (var fieldId in newlyAddedFields
                         .Select(f => f.ID)
                         .OfType<int>()
                         .Where(id => cropFieldIds.Contains(id)))
            {

                // If a match is found, remove the corresponding row from model.Crops
                var cropToDelete = model.Crops.First(c => c.FieldID == fieldId);
                model.Crops.Remove(cropToDelete);
                if (model.FieldList != null && model.FieldList.Contains(fieldId.ToString()))
                {
                    model.FieldList.Remove(fieldId.ToString());
                }

            }
        }
    }

    private static PlanViewModel BindSowingQuestionForCheckAnswer(PlanViewModel model, List<HarvestYearPlanResponse>? harvestYearPlanResponse, bool allSowingAreSame)
    {
        if (model.Crops != null && model.Crops.All(x => x.SowingDate != null) && model.SowingDateQuestion == null && allSowingAreSame && harvestYearPlanResponse.Count >= 1)
        {
            model.SowingDateQuestion = (int)NMP.Commons.Enums.SowingDateQuestion.YesIHaveASingleDateForAllTheseFields;
        }
        return model;
    }

    private async Task<PlanViewModel> BindUpdateCropData(PlanViewModel model, List<HarvestYearPlanResponse>? harvestYearPlanResponse, decimal defaultYield, List<decimal?> yields)
    {
        if (model.CropTypeID == (int)NMP.Commons.Enums.CropTypes.Grass)
        {

            bool allYieldsSame = model.Crops
            .Where(c => c.Yield != null)
            .Select(c => c.Yield.Value)
            .Distinct()
            .Count() == 1;
            model.GrassClassQuestion = allYieldsSame ? (int)NMP.Commons.Enums.YieldQuestion.EnterASingleFigureForAllTheseFields : (int)NMP.Commons.Enums.YieldQuestion.EnterDifferentFiguresForEachField;
        }
        else
        {
            model = BindYieldQuestionForCheckAnswer(model, harvestYearPlanResponse, defaultYield, yields);
        }
        model.Year = Convert.ToInt32(_farmDataProtector.Unprotect(model.EncryptedHarvestYear));
        model.CropType = harvestYearPlanResponse[0].CropTypeName;
        model.Variety = harvestYearPlanResponse[0].CropVariety;
        model.CropGroupName = harvestYearPlanResponse[0].CropGroupName;
        model.PreviousCropGroupName = model.CropGroupName;
        model.OtherCropName = harvestYearPlanResponse[0].OtherCropName;
        model = await BindCropInfo1AndCropInfo2(model, harvestYearPlanResponse[0]);
        return model;
    }

    private static PlanViewModel BindYieldQuestionForCheckAnswer(PlanViewModel model, List<HarvestYearPlanResponse>? harvestYearPlanResponse, decimal defaultYield, List<decimal?> yields)
    {

        bool allAreDefault = yields.All(y => y.HasValue && y.Value == defaultYield);
        bool allSame = yields.Distinct().Count() == 1;
        bool allAreNull = yields.All(y => !y.HasValue);

        if (allAreDefault)
        {
            model.YieldQuestion = (int)NMP.Commons.Enums.YieldQuestion.UseTheStandardFigureForAllTheseFields;
        }
        else if (!allSame && harvestYearPlanResponse.Count > 1)
        {
            model.YieldQuestion = (int)NMP.Commons.Enums.YieldQuestion.EnterDifferentFiguresForEachField;
        }
        else
        {
            model.YieldQuestion = (int)NMP.Commons.Enums.YieldQuestion.EnterASingleFigureForAllTheseFields;
        }
        if (allAreNull && defaultYield == 0)
        {
            model.YieldQuestion = (int)NMP.Commons.Enums.YieldQuestion.NoDoNotEnterAYield;
        }

        return model;
    }

    private async Task<(bool isBasePlan, bool allSowingAreSame, DateTime? firstSowingDate, int counter)> populateCropUpdateData(PlanViewModel model, List<HarvestYearPlanResponse>? harvestYearPlanResponse, bool isBasePlan, bool allSowingAreSame, DateTime? firstSowingDate, int counter, List<decimal?> yields)
    {
        for (int i = 0; i < harvestYearPlanResponse.Count; i++)
        {
            bool isThisCropGrass = (harvestYearPlanResponse[i].CropTypeID == (int)NMP.Commons.Enums.CropTypes.Grass);

            var crop = new Crop();
            model.FieldName = harvestYearPlanResponse[i].FieldName;
            crop.Year = harvestYearPlanResponse[i].Year;
            model.FieldList.Add(harvestYearPlanResponse[i].FieldID.ToString());
            crop.CropOrder = harvestYearPlanResponse[i].CropOrder;
            crop.FieldID = harvestYearPlanResponse[i].FieldID;
            crop.CropGroupName = harvestYearPlanResponse[i].CropGroupName;
            crop.FieldName = harvestYearPlanResponse[i].FieldName;
            crop.CropTypeID = harvestYearPlanResponse[0].CropTypeID;
            crop.SwardManagementID = harvestYearPlanResponse[0].SwardManagementID;
            crop.DefoliationSequenceID = harvestYearPlanResponse[0].DefoliationSequenceID;
            crop.SwardTypeID = harvestYearPlanResponse[0].SwardTypeID;
            crop.PotentialCut = harvestYearPlanResponse[0].PotentialCut;
            model.SwardManagementId = harvestYearPlanResponse[0].SwardManagementID;
            model.DefoliationSequenceId = harvestYearPlanResponse[0].DefoliationSequenceID;
            model.SwardTypeId = harvestYearPlanResponse[0].SwardTypeID;
            model.PotentialCut = harvestYearPlanResponse[0].PotentialCut;
            if (isThisCropGrass)
            {
                int currentSward = (harvestYearPlanResponse[0].Establishment == null || harvestYearPlanResponse[0].Establishment == 0) ? (int)NMP.Commons.Enums.CurrentSward.ExistingSward : (int)NMP.Commons.Enums.CurrentSward.NewSward;
                model.CurrentSward = currentSward;
            }
            else
            {
                model.CurrentSward = null;
            }
            model.GrassSeason = harvestYearPlanResponse[0].Establishment;
            crop.EncryptedCounter = _fieldDataProtector.Protect(counter.ToString());
            crop.PreviousGrass = harvestYearPlanResponse[i].PreviousGrass;
            if (harvestYearPlanResponse[i].PreviousGrass != null)
            {
                model.IsPreviousGrassManaged = true;
            }

            if (harvestYearPlanResponse[i].IsBasePlan != null && (harvestYearPlanResponse[i].IsBasePlan.Value))
            {
                isBasePlan = true;
            }
            (model, crop, allSowingAreSame, firstSowingDate, yields) = BindCropYieldAndSowingDateForCheckAnswer(model, harvestYearPlanResponse, allSowingAreSame, firstSowingDate, yields, i, crop);
            crop.Variety = harvestYearPlanResponse[i].CropVariety;
            crop.ID = harvestYearPlanResponse[i].CropID;
            crop.OtherCropName = harvestYearPlanResponse[i].OtherCropName;
            crop.CropInfo1 = harvestYearPlanResponse[i].CropInfo1;
            crop.CropInfo2 = harvestYearPlanResponse[i].CropInfo2;
            counter++;
            model.Crops.Add(crop);
        }

        model = await BindCropGroupIdAndNameForCheckAnswer(model);
        return (isBasePlan, allSowingAreSame, firstSowingDate, counter);
    }

    private static (PlanViewModel, Crop, bool, DateTime?, List<decimal?>) BindCropYieldAndSowingDateForCheckAnswer(PlanViewModel model, List<HarvestYearPlanResponse> harvestYearPlanResponse, bool allSowingAreSame, DateTime? firstSowingDate, List<decimal?> yields, int i, Crop crop)
    {
        if (decimal.TryParse(harvestYearPlanResponse[i].Yield, out decimal yield))
        {
            crop.Yield = yield;
            model.Yield = yield;
            yields.Add(yield);
        }
        else
        {
            crop.Yield = null;
            yields.Add(null);
        }
        if (harvestYearPlanResponse[i].SowingDate == null)
        {
            crop.SowingDate = null;
            model.SowingDateQuestion = (int)NMP.Commons.Enums.SowingDateQuestion.NoIWillEnterTheDateLater;
        }
        else
        {
            if (firstSowingDate == null)
            {
                firstSowingDate = harvestYearPlanResponse[i].SowingDate;
                model.SowingDate = firstSowingDate.Value;
            }
            else if (firstSowingDate != harvestYearPlanResponse[i].SowingDate)
            {
                allSowingAreSame = false;
                model.SowingDateQuestion = (int)NMP.Commons.Enums.SowingDateQuestion.YesIHaveDifferentDatesForEachOfTheseFields;
            }
            if (harvestYearPlanResponse[i].SowingDate != null)
            {
                crop.SowingDate = harvestYearPlanResponse[i].SowingDate.Value.ToLocalTime();
            }

        }
        return (model, crop, allSowingAreSame, firstSowingDate, yields);
    }

    private async Task<PlanViewModel> BindCropGroupIdAndNameForCheckAnswer(PlanViewModel model)
    {
        List<CropTypeResponse> cropTypeResponseList = (await _fieldLogic.FetchAllCropTypes());
        if (cropTypeResponseList != null)
        {
            CropTypeResponse? cropTypeResponse = cropTypeResponseList.FirstOrDefault(x => x.CropTypeId == model.Crops[0].CropTypeID);
            if (cropTypeResponse != null)
            {
                model.CropGroupId = cropTypeResponse.CropGroupId;
                if (model.CropGroupId != null)
                {
                    model.CropGroup = await _fieldLogic.FetchCropGroupById(model.CropGroupId.Value);
                }

            }
        }
        return model;
    }

    private PlanViewModel BindModelWithEncryptedValues(string? q, string? r, string? t, string? u, string? v, string? w, PlanViewModel model)
    {
        if (!string.IsNullOrWhiteSpace(q))
        {
            model.CropType = _cropDataProtector.Unprotect(q);
        }
        if (!string.IsNullOrWhiteSpace(r))
        {
            model.CropGroupName = _cropDataProtector.Unprotect(r);
            model.EncryptedCropGroupName = r;
        }
        if (!string.IsNullOrWhiteSpace(t))
        {
            model.Year = Convert.ToInt32(_farmDataProtector.Unprotect(t));
            model.EncryptedHarvestYear = t;
        }
        if (!string.IsNullOrWhiteSpace(u))
        {
            model.EncryptedFarmId = u;
        }
        if (!string.IsNullOrWhiteSpace(v))
        {
            model.EncryptedFieldId = v;
            model.FieldID = Convert.ToInt32(_fieldDataProtector.Unprotect(v));
            model.IsComingFromRecommendation = true;
        }
        else
        {
            model.IsComingFromRecommendation = null;
        }
        if (!string.IsNullOrWhiteSpace(w))
        {
            model.CropOrder = Convert.ToInt32(_cropDataProtector.Unprotect(w));
        }
        return model;
    }

    private async Task<List<CropInfoOneResponse>> GetCropInfoOneList(PlanViewModel model)
    {
        List<CropInfoOneResponse> cropInfoOneResponse = await _cropLogic.FetchCropInfoOneByCropTypeId(model.CropTypeID ?? 0, model.FarmRB209CountryID);

        return cropInfoOneResponse;
    }

    public async Task<IActionResult> BackCheckAnswer(Guid? sessionId)
    {
        _logger.LogTrace("Crop Controller : BackCheckAnswer() action called");
        PlanViewModel? model = _cropLogic.GetCropFromSession(sessionId);
        if (model == null)
        {
            _logger.LogError("Crop Controller : Session not found in BackCheckAnswer() action");
            return RedirectToDashboard();
        }

        string action = string.Empty;
        try
        {
            bool isComingFromRec = (model.IsComingFromRecommendation != null && model.IsComingFromRecommendation.Value);
            if (!string.IsNullOrWhiteSpace(model.EncryptedIsCropUpdate) && model.IsComingFromRecommendation == null)
            {
                model.EncryptedHarvestYear = _farmDataProtector.Protect(model.Year.ToString());
                return RedirectToAction(_harvestYearOverviewActionName, new
                {
                    id = model.EncryptedFarmId,
                    year = model.EncryptedHarvestYear,
                    sessionId = model.SessionId
                });
            }
            else if ((!string.IsNullOrWhiteSpace(model.EncryptedIsCropUpdate)) && isComingFromRec)
            {
                model.EncryptedHarvestYear = _farmDataProtector.Protect(model.Year.ToString());
                return RedirectToAction(_recommendationsActionName, new
                {
                    q = model.EncryptedFarmId,
                    r = model.EncryptedFieldId,
                    s = model.EncryptedHarvestYear,
                    sessionId = model.SessionId
                });
            }

            action = await BindActionForBackCheckAnswer(model);
            model.IsCheckAnswer = false;
            _cropLogic.SetCropToSession(model);
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Crop Controller : Exception in BackCheckAnswer() action : {Message} : {StackTrace}", ex.Message, ex.StackTrace);
            TempData[_errorCreatePlan] = ex.Message;
            return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
        }

        string encryptedCounter = FetchEncryptedCounter(model);

        return RedirectToAction(action, new { q = encryptedCounter, sessionId = model.SessionId });
    }



    private async Task<List<CropData>> BindCropDataForCheckAnswer(PlanViewModel model, int? lastGroupNumber, int userId)
    {
        List<CropData> cropEntries = new List<CropData>();
        foreach (Crop crop in model.Crops)
        {
            crop.IsBasePlan = false;
            crop.CreatedOn = DateTime.Now;
            crop.CreatedByID = userId;
            crop.FieldName = null;
            crop.EncryptedCounter = null;
            crop.FieldType = model.CropGroupId == (int)NMP.Commons.Enums.CropGroup.Grass ? (int)NMP.Commons.Enums.FieldType.Grass : (int)NMP.Commons.Enums.FieldType.Arable;
            crop.IsPermanentSward = model.IsPermanentSward;
            crop.IsDefaultFreshWeightYield = model.FreshWeightYieldsPerField?.FirstOrDefault(x => x.FieldId == crop.FieldID)?.IsFreshWeightYieldsDefault;
            if (string.IsNullOrWhiteSpace(model.CropGroupName))
            {
                if (lastGroupNumber != null)
                {
                    crop.CropGroupName = string.Format(Resource.lblCropGroupWithCounter, (lastGroupNumber + 1));
                }
                else
                {
                    crop.CropGroupName = string.Format(Resource.lblCropGroupWithCounter, 1);
                }
            }
            else
            {
                crop.CropGroupName = model.CropGroupName;
            }
            CropData cropData
                = await BindCropEntryForPost(crop, model, userId);
            cropEntries.Add(cropData);
        }
        return cropEntries;
    }
    private async Task<CropData> BindCropEntryForPost(Crop crop, PlanViewModel model, int userId)
    {
        if (model.CropGroupId != (int)NMP.Commons.Enums.CropGroup.Grass)
        {
            return BuildNonGrassCropData(crop, userId);
        }

        (crop, string defoliationSequence) = await BindDataForGrass(model, crop);

        List<ManagementPeriod> managementPeriods = UseDefoliationSequence(model)
            ? BuildPeriodsFromDefoliationSequence(crop, model, defoliationSequence, userId)
            : BuildPeriodsFromFreshWeightYields(crop, model, userId);

        return new CropData
        {
            Crop = crop,
            ManagementPeriods = managementPeriods
        };
    }

    private static CropData BuildNonGrassCropData(Crop crop, int userId)
    {
        return new CropData
        {
            Crop = crop,
            ManagementPeriods = new List<ManagementPeriod>
        {
            new ManagementPeriod
            {
                Defoliation = 1,
                Utilisation1ID = 2,
                CreatedOn = DateTime.Now,
                CreatedByID = userId
            }
        }
        };
    }

    private static bool UseDefoliationSequence(PlanViewModel model)
    {
        return model.FarmRB209CountryID != (int)NMP.Commons.Enums.RB209Country.Scotland
            || model.SwardTypeId == (int)NMP.Commons.Enums.SwardType.GrassWithLowClover;
    }

    private List<ManagementPeriod> BuildPeriodsFromDefoliationSequence(
        Crop crop, PlanViewModel model, string defoliationSequence, int userId)
    {
        var periods = new List<ManagementPeriod>();
        if (defoliationSequence == null)
        {
            return periods;
        }

        int position = 1;
        foreach (char c in defoliationSequence)
        {
            periods.Add(new ManagementPeriod
            {
                Defoliation = position++,
                Utilisation1ID = BindUtilisation1(c),
                Yield = (crop.Yield ?? 0) / model.PotentialCut,
                CreatedOn = DateTime.Now,
                CreatedByID = userId
            });
        }

        return periods;
    }

    private List<ManagementPeriod> BuildPeriodsFromFreshWeightYields(
        Crop crop, PlanViewModel model, int userId)
    {
        var fieldYield = model.FreshWeightYieldsPerField?.FirstOrDefault(x => x.FieldId == crop.FieldID);

        if (fieldYield?.FreshWeightYields == null)
        {
            return new List<ManagementPeriod>();
        }
        crop.Yield = fieldYield.FreshWeightYields.Sum(x => x.Yield);
        return fieldYield.FreshWeightYields
            .Select(y => new ManagementPeriod
            {
                Defoliation = y.Position,
                Utilisation1ID = BindUtilisation1(y.DefoliationSequenceName[0]),
                Yield = y.Yield,
                CreatedOn = DateTime.Now,
                CreatedByID = userId
            })
            .ToList();
    }
    private async Task<(Crop, string)> BindDataForGrass(PlanViewModel model, Crop crop)
    {
        crop.Yield = crop.Yield ?? 0;

        crop.DefoliationSequenceID = model.DefoliationSequenceId;
        crop.SwardTypeID = model.SwardTypeId;
        crop.SwardManagementID = model.SwardManagementId;
        crop.PotentialCut = model.PotentialCut;
        crop.Establishment = model.GrassSeason ?? 0;

        string defoliationSequence = "";
        (DefoliationSequenceResponse defoliationSequenceResponse, _) = await _cropLogic.FetchDefoliationSequencesById(model.DefoliationSequenceId.Value);
        if (defoliationSequenceResponse != null)
        {
            defoliationSequence = defoliationSequenceResponse.DefoliationSequence;
        }
        return (crop, defoliationSequence);
    }
    private static int BindUtilisation1(char defoliationSequence)
    {
        int utilisation1 = 0;

        if (defoliationSequence == 'E')
        {
            utilisation1 = (int)NMP.Commons.Enums.Utilisation1.Establishment;
        }
        else if (defoliationSequence == 'G')
        {
            utilisation1 = (int)NMP.Commons.Enums.Utilisation1.Grazing;
        }
        else if (defoliationSequence == 'S')
        {
            utilisation1 = (int)NMP.Commons.Enums.Utilisation1.Silage;
        }
        else if (defoliationSequence == 'H')
        {
            utilisation1 = (int)NMP.Commons.Enums.Utilisation1.Hay;
        }



        return utilisation1;
    }
    private async Task<int> BindLastGroupName(PlanViewModel model)
    {
        int lastGroupNumber = 0;
        if (string.IsNullOrWhiteSpace(model.CropGroupName))
        {
            (List<HarvestYearPlanResponse> harvestYearPlanResponse, _) = await _cropLogic.FetchHarvestYearPlansByFarmId(model.Year.Value, Convert.ToInt32(_farmDataProtector.Unprotect(model.EncryptedFarmId)));
            if (harvestYearPlanResponse != null)
            {
                var lastGroup = harvestYearPlanResponse.Where(cg => !string.IsNullOrEmpty(cg.CropGroupName) && cg.CropGroupName.StartsWith("Crop group") &&
                                 int.TryParse(cg.CropGroupName.Split(' ')[2], out _))
                                .OrderByDescending(cg => int.Parse(cg.CropGroupName.Split(' ')[2]))
                                .FirstOrDefault();
                if (lastGroup != null)
                {
                    lastGroupNumber = int.Parse(lastGroup.CropGroupName.Split(' ')[2]);
                }
            }
        }
        return lastGroupNumber;
    }
    private async Task<PlanViewModel> BindModelInvalidPropertiesForCheckAnswer(PlanViewModel model, bool isUpdate)
    {


        if (model.CropTypeID != null)
        {
            decimal defaultYield = await _cropLogic.FetchCropTypeDefaultYieldByCropTypeId(model.CropTypeID ?? 0, model.CountryId == (int)NMP.Commons.Enums.FarmCountry.Scotland);
            if (defaultYield > 0)
            {
                ViewBag.DefaultYield = defaultYield;
            }
        }

        await BindFieldListForPost(model, isUpdate);

        if (!string.IsNullOrWhiteSpace(model.CropGroupName))
        {
            ViewBag.EncryptedCropGroupName = _cropDataProtector.Protect(model.CropGroupName);
        }
        if (!string.IsNullOrWhiteSpace(model.CropType))
        {
            ViewBag.EncryptedCropTypeId = _cropDataProtector.Protect(model.CropType);
        }
        if (!string.IsNullOrWhiteSpace(model.CropType))
        {
            model.EncryptedCropType = _cropDataProtector.Protect(model.CropType);
        }
        if (model.CropOrder != null && model.CropOrder > 0)
        {
            model.EncryptedCropOrder = _cropDataProtector.Protect(model.CropOrder.ToString());
        }

        return model;
    }

    private async Task BindFieldListForPost(PlanViewModel model, bool isUpdate)
    {
        int farmID = Convert.ToInt32(_farmDataProtector.Unprotect(model.EncryptedFarmId));
        List<Field> fieldList = await _fieldLogic.FetchFieldsByFarmId(farmID);
        if (isUpdate)
        {
            (List<HarvestYearPlanResponse> harvestYearPlanResponse, Error harvestYearError) = await _cropLogic.FetchHarvestYearPlansByFarmId(model.Year ?? 0, farmID);
            if (string.IsNullOrWhiteSpace(harvestYearError?.Message))
            {
                ViewBag.FieldOptions = harvestYearPlanResponse.Where(x => x.CropGroupName == model.PreviousCropGroupName).Select(x => x.FieldID).ToList();

            }

        }
        else
        {
            if (!string.IsNullOrWhiteSpace(model.EncryptedIsCropUpdate))
            {
                var fieldIds = model.Crops.Select(c => c.FieldID).Distinct();
                fieldList = fieldList.Where(x => fieldIds.Contains(x.ID)).ToList();
            }
            (List<HarvestYearPlanResponse> harvestYearPlanResponse, _) = await _cropLogic.FetchHarvestYearPlansByFarmId(model.Year ?? 0, farmID);

            if (!string.IsNullOrWhiteSpace(model.EncryptedIsCropUpdate))
            {
                var fieldIdsForFilter = fieldList.Select(f => f.ID);
                harvestYearPlanResponse = harvestYearPlanResponse
                    .Where(x => fieldIdsForFilter.Contains(x.FieldID))
                    .ToList();
            }


            ViewBag.FieldOptions = harvestYearPlanResponse.Where(x => x.CropGroupName == model.PreviousCropGroupName).Select(x => x.FieldID).ToList();
        }
    }
    private static string FetchEncryptedCounter(PlanViewModel model)
    {
        if (model.FarmRB209CountryID == (int)NMP.Commons.Enums.FarmCountry.Scotland && model.IsPreviousGrassManaged)
        {
            return model.PreviousGrassEncryptedCounter;
        }
        if (model.CropGroupId != (int)NMP.Commons.Enums.CropGroup.Grass)
        {
            return model.YieldEncryptedCounter;
        }

        if (UseGrassClassCounter(model))
        {
            return FetchGrassClassCounter(model);
        }

        return FetchFreshWeightCounter(model);
    }

    private static bool UseGrassClassCounter(PlanViewModel model)
    {
        return model.FarmRB209CountryID != (int)NMP.Commons.Enums.FarmCountry.Scotland
            || model.SwardTypeId == (int)NMP.Commons.Enums.SwardType.GrassWithLowClover;
    }

    private static string FetchGrassClassCounter(PlanViewModel model)
    {
        return model.GrassClassQuestion != null
            ? model.DryMatterYieldEncryptedCounter
            : model.GrassClassEncryptedCounter;
    }

    private static string FetchFreshWeightCounter(PlanViewModel model)
    {
        bool isLastCropField =
            model.FreshWeightYieldsPerField[model.FreshWeightDefaultCounter - 1].FieldId
            == model.Crops[model.Crops.Count - 1].FieldID;

        return isLastCropField
            ? model.FreshWeightDefaultEncryptedCounter
            : model.FreshWeightManualEncryptedCounter;
    }
    private async Task<string> BindActionForBackCheckAnswer(PlanViewModel model)
    {
        string action = string.Empty;
        if (model.FarmRB209CountryID == (int)NMP.Commons.Enums.FarmCountry.Scotland && model.IsPreviousGrassManaged)
        {
            return _previousGrassManagement;
        }
        if (model.CropGroupId == (int)NMP.Commons.Enums.CropGroup.Grass)
        {
            action = BindActionForBackCheckAnswerGrass(model);
        }
        else
        {
            List<CropInfoOneResponse> cropInfoOneList = await _cropLogic.FetchCropInfoOneByCropTypeId(model.CropTypeID ?? 0, model.FarmRB209CountryID);
            action = await BindActionForBackCheckAnswerForCereal(model, cropInfoOneList);
        }

        return action;
    }

    private static string BindActionForBackCheckAnswerGrass(PlanViewModel model)
    {
        bool isGrazeSilageAndHay = IsGrazeSilageAndHay(model);

        if (!isGrazeSilageAndHay && !IsSingleUseSward(model))
        {
            return string.Empty;
        }

        return IsScotland(model)
            ? BindScotlandGrassAction(model)
            : BindNonScotlandGrassAction(model, isGrazeSilageAndHay);
    }

    private static bool IsScotland(PlanViewModel model)
    {
        return model.FarmRB209CountryID == (int)NMP.Commons.Enums.FarmCountry.Scotland;
    }

    private static bool IsGrazeSilageAndHay(PlanViewModel model)
    {
        return model.SwardManagementId == (int)NMP.Commons.Enums.SwardManagement.GrazingAndSilage
            || model.SwardManagementId == (int)NMP.Commons.Enums.SwardManagement.GrazingAndHay;
    }

    private static bool IsSingleUseSward(PlanViewModel model)
    {
        return model.SwardManagementId == (int)NMP.Commons.Enums.SwardManagement.GrazedOnly
            || model.SwardManagementId == (int)NMP.Commons.Enums.SwardManagement.CutForHayOnly
            || model.SwardManagementId == (int)NMP.Commons.Enums.SwardManagement.CutForSilageOnly;
    }

    private static bool IsHighCloverSward(PlanViewModel model)
    {
        return model.SwardTypeId == (int)NMP.Commons.Enums.SwardType.RedClover
            || model.SwardTypeId == (int)NMP.Commons.Enums.SwardType.GrassWithHighClover;
    }

    private static bool IsDryMatterAction(PlanViewModel model)
    {
        return model.Crops.Count > 1 && model.GrassClassDistinctCount == 1;
    }

    private static string BindScotlandGrassAction(PlanViewModel model)
    {
        if (IsHighCloverSward(model))
        {
            bool isDefaultFreshWeight =
                model.FreshWeightYieldsPerField[model.FreshWeightDefaultCounter - 1]
                    .IsFreshWeightYieldsDefault.Value;

            return isDefaultFreshWeight
                ? _freshWeightYieldsDefault
                : _freshWeightYieldsManual;
        }

        return IsDryMatterAction(model)
            ? _dryMatterYieldActionName
            : _grassGrowthClassActionName;
    }

    private static string BindNonScotlandGrassAction(PlanViewModel model, bool isGrazeSilageAndHay)
    {
        if (model.SwardTypeId == (int)NMP.Commons.Enums.SwardType.Grass)
        {
            return isGrazeSilageAndHay && IsDryMatterAction(model)
                ? _dryMatterYieldActionName
                : _grassGrowthClassActionName;
        }

        return isGrazeSilageAndHay
            ? _defoliationSequenceActionName
            : _defoliationActionName;
    }

    private static async Task<string> BindActionForBackCheckAnswerForCereal(PlanViewModel model, List<CropInfoOneResponse> cropInfoOneList)
    {
        string action = string.Empty;
        bool isCereal = model.CropGroupId == (int)NMP.Commons.Enums.CropGroup.Cereals;
        if (isCereal)
        {
            return _cropInfoTwoActionName;
        }
        else
        {
            if (model.CropTypeID == (int)NMP.Commons.Enums.CropTypes.UncroppedOrFallow)
            {
                action = _cropGroupName;
            }
            else
            {
                bool isUseStandardOrNoYield =
                (model.YieldQuestion == (int)NMP.Commons.Enums.YieldQuestion.UseTheStandardFigureForAllTheseFields || model.YieldQuestion == (int)NMP.Commons.Enums.YieldQuestion.NoDoNotEnterAYield);

                if (model.CropGroupId == (int)NMP.Commons.Enums.CropGroup.Other || cropInfoOneList.Count == 1)
                {
                    action = isUseStandardOrNoYield
                             ? _yieldQuestion
                             : _yield;
                }
                else
                {
                    action = _cropInfoOne;
                }
            }

        }
        return action;
    }

    private IActionResult BackActionForCopyCheckAnswer(PlanViewModel model, bool success)
    {
        model.EncryptedHarvestYear = _farmDataProtector.Protect(model.Year.ToString());
        _cropLogic.RemoveCropSession(model.SessionId);
        _cropLogic.RemoveCropDataBeforeUpdateFromSession(model.SessionId);
        return RedirectToAction(_harvestYearOverviewActionName, new
        {
            id = model.EncryptedFarmId,
            year = model.EncryptedHarvestYear,
            q = _farmDataProtector.Protect(success.ToString()),
            r = model.CropGroupId == (int)NMP.Commons.Enums.CropGroup.Grass ? _cropDataProtector.Protect(string.Format(Resource.MsgCropsAddedForYear, Resource.lblGrass, model.Year)) : _cropDataProtector.Protect(string.Format(Resource.MsgCropsAddedForYear, Resource.lblCrops, model.Year)),
            v = model.CropGroupId == (int)NMP.Commons.Enums.CropGroup.Grass ? _cropDataProtector.Protect(Resource.lblSelectAFieldToSeeItsNutrientRecommendations) : _cropDataProtector.Protect(Resource.MsgForSuccessCrop)//,
                                                                                                                                                                                                                          //   sessionId=model.SessionId
        });
    }

#pragma warning disable S107
    [HttpGet]
    public async Task<IActionResult> HarvestYearOverview(string id, string year, string? q, string? r, string? s, string? t, string? u, string? v, string? w, Guid? sessionId)//w is a link
    {
        _logger.LogTrace("Crop Controller : HarvestYearOverview({Id}, {Year}, {Q}, {R}) action called", id, year, q, r);
        PlanViewModel? model = null;
        try
        {
            _cropLogic.RemoveExcessWinterRainfallFromSession(sessionId);
            _cropLogic.RemoveCropSession(sessionId);
            _cropLogic.RemoveCropDataBeforeUpdateFromSession(sessionId);

            RemoveOrganicDataFromSession(sessionId);
            RemoveFertiliserDataBeforeUpdateFromSession(sessionId);
            RemoveReportDataFromSession(sessionId);
            RemoveStorageCapacityDataFromSession(sessionId);
            RemoveFertiliserManureFromSession(sessionId);
            await BindSuccessMsgForHarvestYearOverviewPage(q, r, v, w, sessionId);

            if (string.IsNullOrWhiteSpace(s) && string.IsNullOrWhiteSpace(u))
            {
                if (!string.IsNullOrWhiteSpace(id))
                {
                    (bool flowControl, IActionResult? value, model) = await BindDataForHarvestYearOverview(id, year);
                    if (!flowControl && value != null)
                    {
                        return value;
                    }
                }
            }
            else
            {
                (bool flowControl, IActionResult? value, model) = await BindHarvestYearOverviewData(id, year, s, t, u, model);
                if (!flowControl && value != null)
                {
                    return value;
                }
            }
            BindNMPTFarmIdAndNameForNavigation(model);
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Crop Controller : Exception in HarvestYearOverview() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);

            ViewBag.Error = ex.Message;
            return RedirectToAction(_plansAndRecordsOverviewActionName, new { id = id, year = year, sessionId = model?.SessionId });

        }
        return View(model);
    }



    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> HarvestYearOverview(PlanViewModel model)
    {
        _logger.LogTrace("Crop Controller : HarvestYearOverview() post action called");
        BindNMPTFarmIdAndNameForNavigation(model);
        if (!ModelState.IsValid)
        {
            return await Task.FromResult(View(model));
        }
        return await Task.FromResult(View(model));
    }
    private async Task<(bool flowControl, IActionResult? value, PlanViewModel?)> BindHarvestYearOverviewData(string id, string year, string? s, string? t, string? u, PlanViewModel? model)
    {
        int? farmId = model?.FarmID;
        int? harvestYear = model?.Year;
        if (!string.IsNullOrWhiteSpace(id) && !string.IsNullOrWhiteSpace(year))
        {
            farmId = Convert.ToInt32(_farmDataProtector.Unprotect(id));
            harvestYear = Convert.ToInt32(_farmDataProtector.Unprotect(year));
        }
        if (farmId != null && harvestYear != null)
        {
            (bool flowControl, IActionResult? value, model) = BindSessionDataForHarvestYearOverview(farmId.Value, harvestYear.Value);
            if (!flowControl && value != null)
            {
                return (flowControl: false, value: value, model);
            }
            if (model != null)
            {
                model = BindSortingData(s, t, u, model);
                BindViewBegForSortingList();
                (FarmResponse? farm, _) = await _farmLogic.FetchFarmByIdAsync(farmId.Value);
                if (farm != null)
                {
                    await BindRainfallDataForHarvestYearOverview(model, farmId.Value, harvestYear.Value, new Error(), farm);
                }
                _cropLogic.SetHarvestYearToSession(model);
            }
        }


        return (flowControl: true, value: null, model);
    }
    private async Task<(bool flowControl, IActionResult? value, PlanViewModel)> BindDataForHarvestYearOverview(string id, string year)
    {
        PlanViewModel model = new PlanViewModel();
        int farmId = Convert.ToInt32(_farmDataProtector.Unprotect(id));
        int harvestYear = Convert.ToInt32(_farmDataProtector.Unprotect(year));
        Error? error = null;
        (model, FarmResponse? farm) = await BindFarmData(model, farmId);

        (bool flowControl, IActionResult? value) = await BindRainfallDataForHarvestYearOverview(model, farmId, harvestYear, error, farm);
        if (!flowControl && value != null)
        {
            return (flowControl: false, value: value, model);
        }
        model.FarmID = farmId;
        model.Year = harvestYear;
        (HarvestYearResponseHeader? harvestYearPlanResponse, error) = await _cropLogic.FetchHarvestYearPlansDetailsByFarmId(harvestYear, farmId);

        if (harvestYearPlanResponse != null)
        {
            List<CropDetailResponse> allCropDetails = harvestYearPlanResponse.CropDetails ?? new List<CropDetailResponse>().ToList();
            if (allCropDetails.Count > 0)
            {
                BindLastModifiedDate(model, allCropDetails);

                model.AnnualRainfall = harvestYearPlanResponse.farmDetails?.Rainfall;
                var harvestYearPlans = new HarvestYearPlans
                {
                    FieldData = new List<HarvestYearPlanFields>(),
                    OrganicManureList = new List<OrganicManureResponse>(),
                    InorganicFertiliserList = new List<InorganicFertiliserResponse>(),
                };

                BindFieldDataForHarvestYearOverviewPage(allCropDetails, harvestYearPlans);
                model.FieldCount = allCropDetails.Select(h => h.FieldID).Distinct().Count();

                (bool isSuccess, IActionResult? actionResult) = await BindOrganicManureDataForHarvestYearOverviewPage(model, error, harvestYearPlanResponse, harvestYearPlans);
                if (!isSuccess && actionResult != null)
                {
                    return (flowControl: false, value: actionResult, model);
                }

                BindFertilizerDataForHarvestYearOverviewPage(harvestYearPlanResponse, harvestYearPlans);
                BindSortingProperties(model);

                BindViewBegForSortingList();
                model.HarvestYearPlans = harvestYearPlans;
                model.EncryptedFarmId = id;
                model.EncryptedHarvestYear = year;
                model.Year = harvestYear;
            }
        }
        _cropLogic.SetHarvestYearToSession(model);

        return (flowControl: true, value: null, model);
    }

    private (bool flowControl, IActionResult? value, PlanViewModel? model) BindSessionDataForHarvestYearOverview(int farmId, int year)
    {
        PlanViewModel? model = null;
        model = _cropLogic.GetHarvestYearFromSession(farmId, year);
        if (model == null)
        {
            _logger.LogError("Crop Controller : Session not found in HarvestYearOverview() action");
            return (flowControl: false, value: RedirectToDashboard(), model: model);
        }

        return (flowControl: true, value: null, model: model);
    }

    private PlanViewModel BindSortingData(string? s, string? t, string? u, PlanViewModel? model)
    {
        if (!string.IsNullOrWhiteSpace(s) && !string.IsNullOrWhiteSpace(u))
        {
            model = _cropLogic.FilterOrganicAndInorganicListForHarvestYearOverview(model, s, u, t);
        }
        else
        {
            BindSortingProperties(model);
        }

        return model;
    }

    private static void BindLastModifiedDate(PlanViewModel? model, List<CropDetailResponse> allCropDetails)
    {
        var latestDate = allCropDetails
          .Where(x => x.LastModifiedOn.HasValue)
          .OrderByDescending(x => x.LastModifiedOn)
          .FirstOrDefault();

        model.LastModifiedOn = latestDate?.LastModifiedOn?.ToString("dd MMM yyyy");
    }

    private async Task<(bool flowControl, IActionResult? value)> BindRainfallDataForHarvestYearOverview(PlanViewModel? model, int farmId, int harvestYear, Error? error, FarmResponse farm)
    {
        string winterRainfallFirstContent = string.Empty;
        bool isScotland = model.FarmRB209CountryID == (int)NMP.Commons.Enums.RB209Country.Scotland;
        (ExcessRainfalls excessRainfalls, error) = await _farmLogic.FetchExcessRainfallsAsync(farmId, harvestYear);

        if (!string.IsNullOrWhiteSpace(error.Message))
        {
            ViewBag.Error = error.Message;
            return (flowControl: false, value: View(_plansAndRecordsOverviewActionName, new { id = model.EncryptedFarmId, year = _farmDataProtector.Protect(model.Year.ToString()) }));
        }
        if (excessRainfalls.WinterRainfall != null)
        {
            await BindExcessRainfallDataForHarvestYearOverviewPage(model, excessRainfalls);
            winterRainfallFirstContent = string.Format(Resource.lblWinterRainfallIs450OrMoreOrLess, model.WinterRainfallName);
            string winterRainfallSecondContent = string.Format(Resource.lblExcessWinterRainfallWithValue, model.ExcessWinterRainfallName);
            string winterRainfallThirdContent = string.Format(Resource.lblChangeWinterRainfallForHarvestYear, harvestYear);
            ViewBag.ExcessRainfallContentFirst = (isScotland ? winterRainfallFirstContent : winterRainfallSecondContent);
            ViewBag.ExcessRainfallContentSecond = (isScotland ? winterRainfallThirdContent : Resource.lblUpdateExcessWinterRainfall);

            return (flowControl: true, value: null);
        }

        model.AnnualRainfall = farm?.Rainfall;
        model.IsExcessOrWinterRainfallUpdated = false;
        winterRainfallFirstContent = string.Format(Resource.lblEnterWinterRainfallForHarvestYear, harvestYear);
        ViewBag.ExcessRainfallContentFirst = (isScotland ? Resource.lblYouHaveNotEnteredWinterRainfall : Resource.lblYouHaveNotEnteredAnyExcessWinterRainfall);
        ViewBag.ExcessRainfallContentSecond = (isScotland ? winterRainfallFirstContent : string.Format(Resource.lblAddExcessWinterRainfallForHarvestYear, harvestYear));



        return (flowControl: true, value: null);
    }

    private async Task<(PlanViewModel, FarmResponse)> BindFarmData(PlanViewModel? model, int farmId)
    {
        (FarmResponse? farm, _) = await _farmLogic.FetchFarmByIdAsync(farmId);
        if (farm != null)
        {
            model.FarmName = farm.Name;
            model.FarmRB209CountryID = farm.RB209CountryID;
            model.CountryId = farm.CountryID;
        }
        return (model, farm);
    }

    private void BindViewBegForSortingList()
    {
        ViewBag.InOrganicListSortByFieldName = _cropDataProtector.Protect(Resource.lblField);
        ViewBag.InOrganicListSortByDate = _cropDataProtector.Protect(Resource.lblDate);
        ViewBag.InOrganicListSortByCropType = _cropDataProtector.Protect(Resource.lblCropType);
        ViewBag.OrganicListSortByFieldName = _cropDataProtector.Protect(Resource.lblField);
        ViewBag.OrganicListSortByDate = _cropDataProtector.Protect(Resource.lblDate);
        ViewBag.OrganicListSortByCropType = _cropDataProtector.Protect(Resource.lblCropType);
    }

    private void BindSortingProperties(PlanViewModel model)
    {
        model.EncryptSortOrganicListOrderByFieldName = _cropDataProtector.Protect(Resource.lblDesc);
        model.EncryptSortOrganicListOrderByDate = _cropDataProtector.Protect(Resource.lblDesc);
        model.EncryptSortOrganicListOrderByCropType = _cropDataProtector.Protect(Resource.lblDesc);
        model.SortInOrganicListOrderByDate = Resource.lblDesc;
        model.SortOrganicListOrderByDate = Resource.lblDesc;
        model.EncryptSortInOrganicListOrderByFieldName = _cropDataProtector.Protect(Resource.lblDesc);
        model.EncryptSortInOrganicListOrderByDate = _cropDataProtector.Protect(Resource.lblDesc);
        model.EncryptSortInOrganicListOrderByCropType = _cropDataProtector.Protect(Resource.lblDesc);
        model.SortInOrganicListOrderByFieldName = null;
        model.SortOrganicListOrderByFieldName = null;
        model.SortInOrganicListOrderByCropType = null;
        model.SortOrganicListOrderByCropType = null;

    }

    private void BindFertilizerDataForHarvestYearOverviewPage(HarvestYearResponseHeader harvestYearPlanResponse, HarvestYearPlans harvestYearPlans)
    {
        if (harvestYearPlanResponse.InorganicFertiliserApplication.Count > 0)
        {
            harvestYearPlans.InorganicFertiliserList = harvestYearPlanResponse.InorganicFertiliserApplication.OrderByDescending(x => x.ApplicationDate).ToList();
            harvestYearPlans.InorganicFertiliserList.ForEach(m => m.EncryptedFertId = _cropDataProtector.Protect(m.ID.ToString()));
            ViewBag.Fertliser = _cropDataProtector.Protect(Resource.lblFertiliser);
            harvestYearPlans.InorganicFertiliserList.ForEach(m => m.EncryptedFieldName = _cropDataProtector.Protect(m.Field.ToString()));
        }
    }

    private async Task<(bool flowControl, IActionResult? value)> BindOrganicManureDataForHarvestYearOverviewPage(PlanViewModel? model, Error? error, HarvestYearResponseHeader harvestYearPlanResponse, HarvestYearPlans harvestYearPlans)
    {
        if (harvestYearPlanResponse.OrganicMaterial.Count > 0)
        {
            harvestYearPlans.OrganicManureList = harvestYearPlanResponse.OrganicMaterial.OrderByDescending(x => x.ApplicationDate).ToList();
            harvestYearPlans.OrganicManureList.ForEach(m => m.EncryptedId = _cropDataProtector.Protect(m.ID.ToString()));
            ViewBag.Organic = _cropDataProtector.Protect(Resource.lblOrganic);
            harvestYearPlans.OrganicManureList.ForEach(m => m.EncryptedFieldName = _cropDataProtector.Protect(m.Field.ToString()));
            foreach (var organic in harvestYearPlans.OrganicManureList)
            {
                (ManureType? manureType, error) = await _mannerLogic.FetchManureTypeByManureTypeId(organic.ManureTypeId.Value);
                if (error == null && manureType != null)
                {
                    organic.RateUnit = manureType.IsLiquid.HasValue && manureType.IsLiquid.Value ? Resource.lblCubicMeters : Resource.lbltonnes;
                }
                else
                {
                    ViewBag.Error = error?.Message;
                    return (flowControl: false, value: View(_plansAndRecordsOverviewActionName, new { id = model.EncryptedFarmId, year = _farmDataProtector.Protect(model.Year.ToString()) }));
                }
            }
        }

        return (flowControl: true, value: null);
    }

    private void BindFieldDataForHarvestYearOverviewPage(List<CropDetailResponse> allCropDetails, HarvestYearPlans harvestYearPlans)
    {
        var groupedResult = allCropDetails
                            .GroupBy(crop => new { crop.CropTypeName, crop.CropGroupName, crop.CropTypeID })
                            .Select(g => new
                            {
                                CropTypeName = g.Key.CropTypeName,
                                CropGroupName = g.Key.CropGroupName,
                                CropTypeID = g.Key.CropTypeID,
                                HarvestPlans = g.ToList()
                            })
                            .OrderBy(g => g.CropTypeName);
        foreach (var group in groupedResult)
        {
            var newField = new HarvestYearPlanFields
            {
                CropTypeID = group.CropTypeID,
                CropTypeName = group.CropTypeName,
                CropGroupName = group.CropGroupName,
                EncryptedCropTypeName = _cropDataProtector.Protect((group.CropTypeName)),
                EncryptedCropGroupName = string.IsNullOrWhiteSpace(group.CropGroupName) ? null : _cropDataProtector.Protect((group.CropGroupName)),
                FieldData = new List<FieldDetails>()
            };
            foreach (var plan in group.HarvestPlans)
            {
                var fieldDetail = new FieldDetails
                {
                    EncryptedFieldId = _fieldDataProtector.Protect(plan.FieldID.ToString()), // Encrypt field ID
                    FieldName = plan.FieldName,
                    PlantingDate = plan.PlantingDate,
                    Yield = plan.Yield,
                    Variety = plan.CropVariety,
                    CropOrder = plan.CropOrder
                };

                if (plan.CropTypeID == (int)NMP.Commons.Enums.CropTypes.Grass && !string.IsNullOrWhiteSpace(plan.Management))
                {
                    List<string> defoliationList = plan.Management
                        .Split(',', StringSplitOptions.RemoveEmptyEntries)
                        .Select(s => s.Trim())
                        .ToList();

                    fieldDetail.Management = CommonHelpers.ShorthandDefoliationSequence(defoliationList);
                }

                newField.FieldData.Add(fieldDetail);
            }
            harvestYearPlans.FieldData.Add(newField);
        }
    }

    private async Task BindExcessRainfallDataForHarvestYearOverviewPage(PlanViewModel? model, ExcessRainfalls excessRainfalls)
    {
        model.ExcessWinterRainfallValue = excessRainfalls.WinterRainfall.Value;
        if (model.FarmRB209CountryID == (int)NMP.Commons.Enums.RB209Country.Scotland)
        {
            model.IsWinterRainfallMoreThan450 = excessRainfalls.WinterRainfall == 500;
            if (model.IsWinterRainfallMoreThan450.Value)
            {
                model.WinterRainfallName = Resource.lbl450OrMore;
            }
            else
            {
                model.WinterRainfallName = Resource.lblLessThan450;
            }
        }
        model.AnnualRainfall = excessRainfalls.WinterRainfall.Value;
        model.IsExcessOrWinterRainfallUpdated = true;
        (List<CommonResponse> excessWinterRainfallOption, _) = await _farmLogic.FetchExcessWinterRainfallOptionAsync();
        if (excessWinterRainfallOption != null && excessWinterRainfallOption.Count > 0)
        {
            CommonResponse? selectedOption = excessWinterRainfallOption.FirstOrDefault(x => x.Value == model.ExcessWinterRainfallValue);
            if (selectedOption != null)
            {
                string excessRainfallName = selectedOption.Name;
                string[] parts = excessRainfallName.Split(new string[] { " - " }, StringSplitOptions.None);
                model.ExcessWinterRainfallName = $"{parts[0]} ({parts[1]})";
                model.ExcessWinterRainfallId = selectedOption.Id;
            }
        }

    }

    private async Task BindSuccessMsgForHarvestYearOverviewPage(string? q, string? r, string? v, string? w, Guid? sessionId)
    {
        if (string.IsNullOrWhiteSpace(q))
        {
            ViewBag.Success = false;
            if (sessionId.HasValue)
            {
                _cropLogic.RemoveCropSession(sessionId);
            }
            return;
        }

        if (!string.IsNullOrWhiteSpace(r))
        {
            TempData["successMsg"] = _cropDataProtector.Unprotect(r);
            if (!string.IsNullOrWhiteSpace(v))
            {
                TempData["successMsgSecond"] = _cropDataProtector.Unprotect(v);
            }
            if (!string.IsNullOrWhiteSpace(w))
            {
                int decryptedFieldId = Convert.ToInt32(_fieldDataProtector.Unprotect(w));

                Field field = await _fieldLogic.FetchFieldByFieldId(decryptedFieldId);
                if (field != null)
                {
                    TempData["fieldName"] = field.Name;
                }
                TempData["successMsgLink"] = w;
            }
        }
        ViewBag.Success = true;
    }
#pragma warning restore S107

    private void RemoveFertiliserManureFromSession(Guid? sessionId)
    {
        if (!sessionId.HasValue)
        {
            return;
        }
        string cacheKey = sessionId + " " + _fertiliserManureKey;

        _farmLogic.RemoveNmptSession(cacheKey);
    }

    private void RemoveStorageCapacityDataFromSession(Guid? sessionId)
    {
        if (!sessionId.HasValue)
        {
            return;
        }
        string cacheKey = sessionId + " " + "StorageCapacityData";

        _farmLogic.RemoveNmptSession(cacheKey);
        cacheKey = sessionId + " " + "StorageCapacityDataBeforeUpdate";

        _farmLogic.RemoveNmptSession(cacheKey);
    }

    private void RemoveReportDataFromSession(Guid? sessionId)
    {
        if (!sessionId.HasValue)
        {
            return;
        }
        string cacheKey = sessionId + " " + "ReportData";

        _farmLogic.RemoveNmptSession(cacheKey);
        cacheKey = sessionId + " " + "LivestockDataBeforeUpdate";

        _farmLogic.RemoveNmptSession(cacheKey);
    }

    private void RemoveFertiliserDataBeforeUpdateFromSession(Guid? sessionId)
    {
        if (!sessionId.HasValue)
        {
            return;
        }
        string cacheKey = sessionId + " " + _fertiliserDataBeforeUpdateKey;

        _farmLogic.RemoveNmptSession(cacheKey);
    }
    private void RemovePreviousCroppingFromSession(Guid? sessionId)
    {
        if (!sessionId.HasValue)
        {
            return;
        }

        string cacheKey = sessionId + " " + _previousCroppingSessionKey;
        _farmLogic.RemoveNmptSession(cacheKey);
        cacheKey = sessionId + " " + "SnsData";
        _farmLogic.RemoveNmptSession(cacheKey);

    }
    private void RemoveOrganicDataFromSession(Guid? sessionId)
    {
        if (!sessionId.HasValue)
        {
            return;
        }
        string cacheKey = sessionId + " " + _organicDataBeforeUpdateKey;

        _farmLogic.RemoveNmptSession(cacheKey);
        cacheKey = sessionId + " " + _organicManureKey;

        _farmLogic.RemoveNmptSession(cacheKey);

    }


    private void RemoveInoganicAndOrganicSession(Guid? sessionId)
    {
        if (!sessionId.HasValue)
        {
            return;
        }
        RemoveFertiliserDataBeforeUpdateFromSession(sessionId);
        RemoveOrganicDataFromSession(sessionId);
        string cacheKey = sessionId + " " + _fertiliserManureKey;
        _farmLogic.RemoveNmptSession(cacheKey);
    }


    private async Task<PlanViewModel> FetchOldestPrviousCropping(PlanViewModel model, int farmId, List<PlanSummaryResponse> planSummaryResponse)
    {
        (int? topPrevCroppingYear, _) = await _previousCroppingLogic.FetchPreviousCroppingYearByFarmdId(farmId);
        if (topPrevCroppingYear > 0)
        {
            DateTime currentDate = DateTime.Now;
            DateTime harvestYearEndDate = new DateTime(currentDate.Year, 7, 31, 00, 00, 00, DateTimeKind.Unspecified);
            int currentHarvestYear = 0;
            if (currentDate > harvestYearEndDate)
            {
                currentHarvestYear = currentDate.Year + 1;
            }
            else
            {
                currentHarvestYear = currentDate.Year;
            }

            //To show the list Create Plan for year (2023,2024,..) 
            List<int> yearList = new List<int>();
            model = FetchDataForPlanAndRecords(model, planSummaryResponse, topPrevCroppingYear, currentHarvestYear, yearList);
        }

        if (model.HarvestYear?.Count > 0)
        {
            model.HarvestYear = model.HarvestYear.OrderByDescending(x => x.Year).ToList();
        }

        return model;
    }

    private PlanViewModel FetchDataForPlanAndRecords(PlanViewModel model, List<PlanSummaryResponse> planSummaryResponse, int? topPrevCroppingYear, int currentHarvestYear, List<int> yearList)
    {
        if (planSummaryResponse != null && planSummaryResponse.Count > 0)
        {
            model = FetchHarvestYearList(model, planSummaryResponse, topPrevCroppingYear, currentHarvestYear, yearList, true);
        }
        else
        {
            // if there is no plans on farm and last harvest year and current harvest year is same then show next year plan link as well along with last harvest year.
            if (topPrevCroppingYear == currentHarvestYear)
            {
                currentHarvestYear++;
            }
            for (int i = topPrevCroppingYear.GetValueOrDefault(); i <= currentHarvestYear; i++)
            {
                var harvestYear = new HarvestYear
                {
                    Year = i,
                    EncryptedYear = _farmDataProtector.Protect(i.ToString()),
                    IsAnyPlan = false
                };

                if (topPrevCroppingYear == i)
                {
                    harvestYear.IsThisOldYear = true;
                }
                model.HarvestYear?.Add(harvestYear);
            }
        }

        return model;
    }


    private async Task<(PlanViewModel, List<PlanSummaryResponse>)> FetchPlanAndCropYourPlanData(string? year, PlanViewModel model, int farmId, bool isCropPlanData)
    {
        List<PlanSummaryResponse> planSummaryResponse = await _cropLogic.FetchPlanSummaryByFarmId(farmId, 0);
        planSummaryResponse.RemoveAll(x => x.Year == 0);
        planSummaryResponse = planSummaryResponse.OrderByDescending(x => x.Year).ToList();
        model.EncryptedHarvestYearList = new List<string>();
        foreach (var planSummary in planSummaryResponse)
        {
            model.EncryptedHarvestYearList.Add(_farmDataProtector.Protect(planSummary.Year.ToString()));
        }
        if (!string.IsNullOrWhiteSpace(year))
        {
            model.EncryptedHarvestYear = year;
            if (isCropPlanData)
            {
                model.Year = Convert.ToInt32(_farmDataProtector.Unprotect(model.EncryptedHarvestYear));
            }
        }

        ViewBag.PlanSummaryList = planSummaryResponse;
        return (model, planSummaryResponse);
    }
    [HttpGet]
    public async Task<IActionResult> PlansAndRecordsOverview(string id, string? year, string? q, Guid? sessionId)
    {
        _logger.LogTrace("Crop Controller : PlansAndRecordsOverview({Id}, {Year}) action called", id, year);
        PlanViewModel model = new PlanViewModel();

        RemoveInoganicAndOrganicSession(sessionId);
        _cropLogic.RemoveCropSession(sessionId);
        RemovePreviousCroppingFromSession(sessionId);
        _cropLogic.RemoveCropDataBeforeUpdateFromSession(sessionId);
        _cropLogic.RemoveExcessWinterRainfallFromSession(sessionId);
        RemoveReportDataFromSession(sessionId);
        RemoveStorageCapacityDataFromSession(sessionId);
        if (!string.IsNullOrWhiteSpace(id) && !string.IsNullOrWhiteSpace(year))
        {
            int farmId = Convert.ToInt32(_farmDataProtector.Unprotect(id));
            int harvestYear = Convert.ToInt32(_farmDataProtector.Unprotect(year));
            _cropLogic.RemoveHarvestYearFromSession(farmId, harvestYear);
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            TempData["successMsg"] = _cropDataProtector.Unprotect(q);
            ViewBag.Success = true;
        }
        if (!string.IsNullOrWhiteSpace(id))
        {
            int farmId = Convert.ToInt32(_farmDataProtector.Unprotect(id));
            (FarmResponse? farm, _) = await _farmLogic.FetchFarmByIdAsync(farmId);
            model.FarmName = farm?.Name;
            (model, List<PlanSummaryResponse> planSummaryResponse) = await FetchPlanAndCropYourPlanData(year, model, farmId, false);

            //fetch oldest previous cropping
            model = await FetchOldestPrviousCropping(model, farmId, planSummaryResponse);

            model.EncryptedFarmId = id;
            BindNMPTFarmIdAndNameForNavigation(model);

        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PlansAndRecordsOverview(PlanViewModel model)
    {
        _logger.LogTrace("Crop Controller : PlansAndRecordsOverview() post action called");
        BindNMPTFarmIdAndNameForNavigation(model);
        if (!ModelState.IsValid)
        {
            return await Task.FromResult(View(model));
        }
        return View(model);
    }
    private void RemoveFieldJourneySession(Guid? sessionId)
    {
        string cacheKey = sessionId + " " + "FieldDataBeforeUpdate";
        _farmLogic.RemoveNmptSession(cacheKey);

        cacheKey = sessionId + " " + "FieldRemove";
        _farmLogic.RemoveNmptSession(cacheKey);

        cacheKey = sessionId + " " + "FieldData";
        _farmLogic.RemoveNmptSession(cacheKey);
    }
    private PlanViewModel FetchHarvestYearList(PlanViewModel model, List<PlanSummaryResponse> planSummaryResponse, int? topPrevCroppingYear, int currentHarvestYear, List<int> yearList, bool isComingFromPlanAndOverview)
    {
        foreach (var item in planSummaryResponse)
        {
            yearList.Add(item.Year);
        }

        for (int j = 0; j < planSummaryResponse.Count; j++)
        {
            var harvestNewYear = new HarvestYear
            {
                Year = planSummaryResponse[j].Year,
                EncryptedYear = _farmDataProtector.Protect(planSummaryResponse[j].Year.ToString()),
                LastModifiedOn = planSummaryResponse[j].LastModifiedOn,
                IsAnyPlan = true
            };
            model.HarvestYear?.Add(harvestNewYear);
        }

        int minYear = topPrevCroppingYear < planSummaryResponse.Min(x => x.Year) ? topPrevCroppingYear.GetValueOrDefault() : planSummaryResponse.Min(x => x.Year) - 1;
        int maxYear = planSummaryResponse.Max(x => x.Year) < currentHarvestYear ? currentHarvestYear : planSummaryResponse.Max(x => x.Year) + 1;
        for (int i = minYear; i <= maxYear; i++)
        {
            if (!yearList.Contains(i))
            {
                var harvestYear = new HarvestYear
                {
                    Year = i,
                    EncryptedYear = _farmDataProtector.Protect(i.ToString()),
                    IsAnyPlan = false
                };
                if (isComingFromPlanAndOverview && minYear == i)
                {
                    harvestYear.IsThisOldYear = true;
                }
                model.HarvestYear?.Add(harvestYear);
            }
        }
        return model;
    }


    [HttpGet]
    public async Task<IActionResult> Recommendations(string q, string r, string? s, string? t, string? u, string? sns, Guid? sessionId)//q=farmId,r=fieldId,s=harvestYear
    {
        _logger.LogTrace("Crop Controller : Recommendations({Q}, {R}, {S}) action called", q, r, s);
        RecommendationViewModel model = new RecommendationViewModel();
        Error? error = null;
        int decryptedFarmId = 0;
        int decryptedFieldId = 0;
        int decryptedHarvestYear = 0;
        List<RecommendationHeader>? recommendations = null;
        try
        {
            RemoveSessionForRecommendation(sessionId);

            BindSuccessMsgForRecommendation(sns, t, u);

            (model, decryptedFarmId, decryptedFieldId, decryptedHarvestYear) = await BindParameterPropertiesForRecommendation(q, r, s, model, decryptedFarmId, decryptedFieldId, decryptedHarvestYear);


            (List<HarvestYearPlanResponse> harvestYearPlanResponse, error) = await _cropLogic.FetchHarvestYearPlansByFarmId(decryptedHarvestYear, decryptedFarmId);
            if (!string.IsNullOrWhiteSpace(error?.Message))
            {
                TempData[_errorOnHarvestYearOverview] = error.Message;
                return RedirectToAction(_harvestYearOverviewActionName, new
                {
                    id = q,
                    year = s,
                    sessionId = sessionId
                });
            }
            bool isAllBasePlan = harvestYearPlanResponse.All(h => ((h.IsBasePlan != null) && (h.IsBasePlan.Value)));
            if (isAllBasePlan)
            {
                ViewBag.AddMannerDisabled = true;
            }

            (recommendations, error) = await _cropLogic.FetchRecommendationByFieldIdAndYear(decryptedFieldId, decryptedHarvestYear);
            if (!string.IsNullOrWhiteSpace(error?.Message))
            {
                TempData[_errorOnHarvestYearOverview] = error.Message;
                return RedirectToAction(_harvestYearOverviewActionName, new
                {
                    id = q,
                    year = s,
                    sessionId = sessionId
                });
            }
            if (recommendations.Any())
            {
                ViewBag.IsComingFromRecommendation = _cropDataProtector.Protect(Resource.lblFalse.ToString());
                string firstCropName = string.Empty;
                (bool flowControl, IActionResult? value, model, firstCropName) = await BindAllRecommendationData(q, s, model, error, recommendations, firstCropName);
                if (!flowControl && value != null)
                {
                    return value;
                }

                await BindPreviousCropping(s, model, error, decryptedFieldId, decryptedHarvestYear, firstCropName);
            }
            ViewBag.NMPTFarmId = model?.EncryptedFarmId;
            ViewBag.NMPTFarmName = model?.FarmName;
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Crop Controller : Exception in Recommendations() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData[_errorOnHarvestYearOverview] = string.Concat(error != null ? error.Message : "", ex.Message);
            return RedirectToAction(_harvestYearOverviewActionName, new
            {
                id = q,
                year = s,
                sessionId = sessionId
            });
        }

        return View(model);
    }

    private async Task BindPreviousCropping(string? s, RecommendationViewModel model, Error? error, int decryptedFieldId, int decryptedHarvestYear, string firstCropName)
    {
        bool isScotland = model.FarmRB209CountryID == (int)NMP.Commons.Enums.RB209Country.Scotland;
        List<int> yearsToCheck = GetYearsToCheck(decryptedHarvestYear, isScotland);
        int previousYearCountToCheck = isScotland ? 1 : 3;

        int count = 0;
        List<int> missingYears = new List<int>();
        List<Crop> planList = await _cropLogic.FetchCropsByFieldId(decryptedFieldId);
        if (planList.Count > 0)
        {
            count = planList.Count(x => yearsToCheck.Contains(x.Year));
            missingYears = yearsToCheck.Where(year => !planList.Any(x => x.Year == year)).ToList();
        }

        if (count >= previousYearCountToCheck || missingYears.Count == 0)
        {
            return;
        }

        (List<PreviousCroppingData> previousCropping, error) = await _previousCroppingLogic.FetchDataByFieldId(decryptedFieldId, null);
        if (previousCropping == null)
        {
            return;
        }

        if (previousCropping.Count > 0)
        {
            previousCropping = previousCropping.Where(x => missingYears.Contains(x.HarvestYear.Value)).ToList();
        }

        if (missingYears.Count != previousCropping.Count)
        {
            SetPreviousCroppingMessages(s, model, firstCropName, decryptedHarvestYear, isScotland);
        }
    }

    private static List<int> GetYearsToCheck(int harvestYear, bool isScotland)
    {
        return isScotland
            ? new List<int> { harvestYear - 1 }
            : new List<int> { harvestYear - 1, harvestYear - 2, harvestYear - 3 };
    }

    private void SetPreviousCroppingMessages(string? s, RecommendationViewModel model, string firstCropName, int harvestYear, bool isScotland)
    {
        ViewBag.PreviousYear = s;
        ViewBag.IsThereAnyPreviousCropping = false;
        TempData["PreviousCroppingContentOne"] = Resource.lblRecommendationNotAvailable;

        if (isScotland)
        {
            TempData["PreviousCroppingContentSecond"] = string.Format(Resource.lblToGetRecommendationsForPreviousYear, firstCropName, harvestYear, model.FieldName);
            TempData["PreviousCroppingContentThird"] = string.Format(Resource.lblAddLastYearHistoryToCropDetailsFor, model.FieldName);
        }
        else
        {
            TempData["PreviousCroppingContentSecond"] = string.Format(Resource.lblPreviousCroppingContentOnRecommendation, firstCropName, harvestYear, model.FieldName);
            TempData["PreviousCroppingContentThird"] = string.Format(Resource.lblAddYearCropDetailsForFieldName, model.FieldName);
        }
    }

    private void BindSuccessMsgForRecommendation(string? sns, string? t, string? u)
    {
        if (!string.IsNullOrWhiteSpace(sns))
        {
            TempData["successSnsAnalysis"] = _cropDataProtector.Unprotect(sns);
        }

        if (!string.IsNullOrWhiteSpace(t))
        {
            ViewBag.Success = true;
            TempData["successMsg"] = _cropDataProtector.Unprotect(t);
            if (!string.IsNullOrWhiteSpace(u))
            {
                TempData["successMsgSecond"] = _cropDataProtector.Unprotect(u);
            }
        }

    }
    public void RemoveSessionForRecommendation(Guid? sessionId)
    {
        RemoveOrganicDataFromSession(sessionId);
        RemoveFertiliserDataBeforeUpdateFromSession(sessionId);
        RemoveFertiliserManureFromSession(sessionId);
        _cropLogic.RemoveCropSession(sessionId);
        _cropLogic.RemoveCropDataBeforeUpdateFromSession(sessionId);
        RemovePreviousCroppingFromSession(sessionId);
    }
    private async Task<(bool flowControl, IActionResult? value, RecommendationViewModel, string)> BindAllRecommendationData(string q, string? s, RecommendationViewModel model, Error? error, List<RecommendationHeader> recommendations, string firstCropName)
    {
        int cropCounter = 0;

        (model, firstCropName) = await _cropLogic.BindDataForRecommendation(q, s, model, error, recommendations, firstCropName);

        foreach (var recommendation in recommendations)
        {
            var crop = recommendation.Crops;
            CropViewModel? matchingCrop = model.Crops?.FirstOrDefault(c => c.ID == crop.ID);
            cropCounter++;
            if (crop?.CropTypeID == (int)NMP.Commons.Enums.CropTypes.Grass && matchingCrop != null)
            {
                await BindGrassDataForRecommendation(model, recommendation, crop, matchingCrop);
            }

            await BindViewBegForRecommendation(cropCounter, crop);
            string defolicationName = await _cropLogic.BindDefoliationNameForRecommendation(recommendation, crop);


            string[]? defolicationParts = defolicationName?.Split(',', StringSplitOptions.RemoveEmptyEntries);
            int defIndex = 0;
            if (recommendation.RecommendationData?.Any() == true)
            {
                foreach (var recData in recommendation.RecommendationData)
                {
                    string defoliationSequenceName = _cropLogic.BindDefoliationSequenceNameForRecommendation(defolicationParts, defIndex);
                    model = _cropLogic.BindManagementPeriodForRecommendation(model, recData, defoliationSequenceName);

                    defIndex++;
                    (bool flowControl, IActionResult? value, model, firstCropName) = await BindRecOrgAndFertForRecommendation(q, s, model, error, firstCropName, recData);
                    if (!flowControl && value != null)
                    {
                        return (flowControl, value, model, firstCropName);
                    }
                }
            }
        }

        return (flowControl: true, value: null, model, firstCropName);
    }

    private async Task BindGrassDataForRecommendation(RecommendationViewModel model, RecommendationHeader recommendation, CropViewModel? crop, CropViewModel? matchingCrop)
    {      
            if (!string.IsNullOrWhiteSpace(recommendation.Crops.DefoliationSequenceName))
            {
                List<string> defoliationList = recommendation.Crops.DefoliationSequenceName
                    .Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(s => s.Trim())
                    .ToList();
                matchingCrop.DefoliationSequenceName = CommonHelpers.ShorthandDefoliationSequence(defoliationList);
            }
            matchingCrop.CurrentSward = (crop.Establishment == (int)NMP.Commons.Enums.Season.Autumn || crop.Establishment == (int)NMP.Commons.Enums.Season.Spring) ? Resource.lblNewSwards : Resource.lblExistingSwards;
            List<int> fields = new List<int> { crop.FieldID ?? 0 };
            if (model.FarmRB209CountryID == (int)NMP.Commons.Enums.RB209Country.Scotland)
            {
                (List<GrassSiteClassResponse>? grassSiteClasses, _) = await _cropLogic.FetchGrassSiteClass(fields);
                if (grassSiteClasses != null && grassSiteClasses.Count > 0)
                {
                    matchingCrop.SiteClass = grassSiteClasses[0]?.SiteClass;
                }
                (List<ManagementPeriod> managementPeriodList, _) =
           await _cropLogic.FetchManagementperiodByCropId(crop.ID ?? 0, false);
                (DefoliationSequenceResponse defoliationSequenceResponse, _) =
                        await _cropLogic.FetchDefoliationSequencesById(crop.DefoliationSequenceID.Value);
                var fieldYield = new FreshWeightYieldForFieldViewModel
                {
                    FieldId = crop.FieldID ?? 0,
                    FieldName = crop.FieldName,
                    IsFreshWeightYieldsDefault = crop.IsDefaultFreshWeightYield,
                    FreshWeightYields = managementPeriodList
                    .Select((period, index) => new FreshWeightYieldViewModel
                    {
                        Position = period.Defoliation,
                        Yield = Convert.ToInt32(period.Yield),
                        DefoliationName = GetDefoliationName(index),
                        DefoliationSequenceName = GetCutOrGrazingName(
                            defoliationSequenceResponse.DefoliationSequence[index])
                    })
                    .ToList()
                };

                ViewBag.FieldYield = fieldYield;
            }
            else
            {
                (List<GrassGrowthClassResponse>? grassGrowthClasses, _) = await _cropLogic.FetchGrassGrowthClass(fields);
                if (grassGrowthClasses != null && grassGrowthClasses.Count > 0)
                {
                    matchingCrop.GrowthClass = grassGrowthClasses[0]?.GrassGrowthClassName;
                }
            }
        
    }

    private async Task BindViewBegForRecommendation(int cropCounter, CropViewModel crop)
    {
        if (crop.CropTypeID == (int)NMP.Commons.Enums.CropTypes.Grass && crop.PotentialCut != null)
        {
            var potentialCuts = new[]
            {
                                    Resource.lblOne.ToLower(), Resource.lblTwo.ToLower(), Resource.lblThree.ToLower(), Resource.lblFour.ToLower(),
                                    Resource.lblFive.ToLower(), Resource.lblSix.ToLower(), Resource.lblSeven.ToLower(), Resource.lblEight.ToLower(), Resource.lblNine.ToLower()
                                };
            (DefoliationSequenceResponse defoliationSequence, _) = await _cropLogic.FetchDefoliationSequencesById(crop.DefoliationSequenceID.Value);
            
                BindGrassHeadingForRecommendation(cropCounter, crop, potentialCuts, defoliationSequence);
            
        }

    }

    private void BindGrassHeadingForRecommendation(int cropCounter, CropViewModel crop, string[] potentialCuts, DefoliationSequenceResponse defoliationSequence)
    {
        bool defoliationSequenceDescription = defoliationSequence.DefoliationSequenceDescription.Contains(Resource.lblEstablishment);
        bool isDefoliationSequenceHaveGrazing =
           defoliationSequence.DefoliationSequenceDescription
               .Split(',')
               .Any(x => x.Trim().Equals(Resource.lblGrazing, StringComparison.OrdinalIgnoreCase));
        bool isDefoliationSequenceAllHaveGrazing =
defoliationSequence.DefoliationSequenceDescription
    .Split(',')
    .All(x => x.Trim().Equals(Resource.lblGrazing, StringComparison.OrdinalIgnoreCase));
        bool isDefoliationSequenceAllHaveHay =
defoliationSequence.DefoliationSequenceDescription
   .Split(',')
   .All(x => x.Trim().Equals(Resource.lblHay, StringComparison.OrdinalIgnoreCase));
        string grassHeading = string.Empty;

        if (defoliationSequenceDescription)
        {
            if (isDefoliationSequenceAllHaveGrazing)
            {
                grassHeading = string.Format(Resource.lblThereAreCountOnlyGrazingWithEstablishment, potentialCuts[((int)crop.PotentialCut - 1)]);
            }
            else if (!isDefoliationSequenceHaveGrazing)
            {
                grassHeading = string.Format(Resource.lblThereAreCountCutsPlusEstablishment, potentialCuts[((int)crop.PotentialCut - 1)]);

            }
            else
            {
                grassHeading = string.Format(Resource.lblThereAreCountCutsAndGrazingsPlusEstablishment, potentialCuts[((int)crop.PotentialCut - 1)]);
            }

        }
        else
        {
            if (isDefoliationSequenceAllHaveHay)
            {
                grassHeading = string.Format(Resource.lblThereAreCountAllHay, potentialCuts[((int)crop.PotentialCut - 1)]);
            }
            else if (isDefoliationSequenceAllHaveGrazing)
            {
                grassHeading = string.Format(Resource.lblThereAreCountAllGrazing, potentialCuts[((int)crop.PotentialCut - 1)]);
            }
            else if (!isDefoliationSequenceHaveGrazing)
            {
                grassHeading = string.Format(Resource.lblThereAreCountCuts, potentialCuts[((int)crop.PotentialCut - 1)]);

            }
            else
            {
                grassHeading = string.Format(Resource.lblThereAreCountCutsAndGrazings, potentialCuts[((int)crop.PotentialCut - 1)]);
            }
        }
        if (cropCounter == 1)
        {
            ViewBag.GrassHeadingCropOne = grassHeading;
        }
        else if (cropCounter == 2)
        {
            ViewBag.GrassHeadingCropTwo = grassHeading;
        }
    }

    private async Task<(bool flowControl, IActionResult? value, RecommendationViewModel, string)> BindRecOrgAndFertForRecommendation(string q, string? s, RecommendationViewModel model, Error? error, string firstCropName, RecommendationData recData)
    {
        CommonHelpers commonHelpers = new CommonHelpers();
        if (recData.Recommendation != null)
        {
            var rec = commonHelpers.FetchRecommendation(recData.Recommendation);
            model.Recommendations.Add(rec);

        }
        if (recData.RecommendationComments != null && recData.RecommendationComments.Any())
        {
            model = _cropLogic.BindRecommendationCommentForRecommendation(model, recData);
        }

        if (recData.OrganicManures.Count > 0)
        {
            foreach (var item in recData.OrganicManures)
            {
                (ManureType? manureType, error) = await _mannerLogic.FetchManureTypeByManureTypeId(item.ManureTypeID);
                if (error == null && manureType != null)
                {
                    model = _cropLogic.BindOrganicManureDataForRecommendation(model, item, manureType);
                }
                else
                {
                    return (flowControl: false, value: RedirectToAction(_harvestYearOverviewActionName, new
                    {
                        id = q,
                        year = s
                    }), model, firstCropName);
                }
            }

            ViewBag.OrganicManure = _cropDataProtector.Protect(Resource.lblOrganic);
            model.OrganicManures = model.OrganicManures.OrderByDescending(x => x.ApplicationDate).ToList();
        }
        if (recData.FertiliserManures.Count > 0)
        {
            model = _cropLogic.BindFertiliserDataForRecommendation(model, recData);
            ViewBag.Fertiliser = _cropDataProtector.Protect(Resource.lblFertiliser);
            model.FertiliserManures = model.FertiliserManures.OrderByDescending(x => x.ApplicationDate).ToList();

        }

        return (flowControl: true, value: null, model, firstCropName);
    }

    private async Task<(RecommendationViewModel model, int decryptedFarmId, int decryptedFieldId, int decryptedHarvestYear)> BindParameterPropertiesForRecommendation(string q, string r, string? s, RecommendationViewModel model, int decryptedFarmId, int decryptedFieldId, int decryptedHarvestYear)
    {
        if (!string.IsNullOrWhiteSpace(q))
        {
            decryptedFarmId = Convert.ToInt32(_farmDataProtector.Unprotect(q));
            (FarmResponse? farm, _) = await _farmLogic.FetchFarmByIdAsync(decryptedFarmId);
            if (farm != null)
            {
                model.FarmName = farm.Name;
                model.FarmRB209CountryID = farm.RB209CountryID;
                ViewBag.CountryId = farm.CountryID;
            }
            model.EncryptedFarmId = q;
        }

        if (!string.IsNullOrWhiteSpace(r))
        {
            decryptedFieldId = Convert.ToInt32(_fieldDataProtector.Unprotect(r));
            model.EncryptedFieldId = r;
        }

        if (!string.IsNullOrWhiteSpace(s))
        {
            decryptedHarvestYear = Convert.ToInt32(_farmDataProtector.Unprotect(s));
            model.EncryptedHarvestYear = s;
        }

        return (model, decryptedFarmId, decryptedFieldId, decryptedHarvestYear);
    }

    private async Task<(List<int>, List<int>)> FetchAllowedFieldsForSecondCrop(List<HarvestYearPlanResponse> harvestYearPlanResponse, int harvestYear, int cropTypeId, PlanViewModel model, bool isUpdate = false, List<Crop>? updatedCrop = null, int? rb209CountryId = 3)
    {

        List<int> fieldRemoveList = await BindFieldRemoveListForSecondCrop(cropTypeId, harvestYear, isUpdate, rb209CountryId, updatedCrop);

        List<int> fieldsAllowedForSecondCrop = await BindFieldsAllowedForSecondCrop(harvestYearPlanResponse, harvestYear, cropTypeId, model, rb209CountryId ?? 3);
        return (fieldsAllowedForSecondCrop, fieldRemoveList);
    }

    private async Task<List<int>> BindFieldRemoveListForSecondCrop(int cropTypeId, int harvestYear, bool isUpdate = false, int? rb209CountryId = 3, List<Crop>? updatedCrop = null)
    {
        List<int> fieldRemoveList = new List<int>();
        if (updatedCrop != null)
        {
            foreach (var crop in updatedCrop)
            {
                if (crop.CropOrder == 2)
                {
                    List<Crop> cropsResponse = await _cropLogic.FetchCropsByFieldId(crop.FieldID.Value);
                    int cropPlanCount = cropsResponse.Count(x => x.Year == harvestYear && !x.Confirm);
                    int firstCropType = cropsResponse.Where(x => x.Year == harvestYear && !x.Confirm && x.CropOrder == 1).Select(c => c.CropTypeID.Value).FirstOrDefault();
                    fieldRemoveList = await BindFieldRemoveList(cropPlanCount, cropTypeId, firstCropType, crop, fieldRemoveList, rb209CountryId, isUpdate);
                }
            }
        }
        return fieldRemoveList;
    }

    private async Task<List<int>> BindFieldRemoveList(int cropPlanCount, int cropTypeId, int firstCropType, Crop crop, List<int> fieldRemoveList, int? rb209CountryId = 3, bool isUpdate = false)
    {
        if (isUpdate && cropPlanCount == 2)
        {
            List<int>? secondCropList = await _cropLogic.FetchSecondCropListByFirstCropId(firstCropType, rb209CountryId ?? 3);
            if (!secondCropList.Any() || !secondCropList.Contains(cropTypeId))
            {
                fieldRemoveList.Add(crop.FieldID.Value);
            }
        }
        return fieldRemoveList;
    }
    private async Task<List<int>> BindFieldsAllowedForSecondCrop(List<HarvestYearPlanResponse> harvestYearPlanResponse, int harvestYear, int cropTypeId, PlanViewModel model, int? rb209CountryId = 3)
    {
        List<int> fieldsAllowedForSecondCrop = new List<int>();
        foreach (var firstCropPlans in harvestYearPlanResponse)
        {
            List<Crop> cropsResponse = await _cropLogic.FetchCropsByFieldId(firstCropPlans.FieldID);
            int cropPlanCount = cropsResponse.Count(x => x.Year == harvestYear && !x.Confirm);
            if (cropPlanCount == 1 || model.FieldList == null || (model.FieldList != null && !model.FieldList.Contains(firstCropPlans.FieldID.ToString())))
            {
                List<int> secondCropList = await _cropLogic.FetchSecondCropListByFirstCropId(firstCropPlans.CropTypeID, rb209CountryId ?? 3);
                if (secondCropList.Contains(cropTypeId))
                {
                    fieldsAllowedForSecondCrop.Add(firstCropPlans.FieldID);
                }
            }
        }
        return fieldsAllowedForSecondCrop;
    }

    private async Task<bool> IsSecondCropAllowed(List<CropDetailResponse> CropDetailResponse, int rb209CountryId)
    {
        bool isSecondCropAllowed = false;
        foreach (var firstCropPlans in CropDetailResponse)
        {
            List<int> secondCropList = await _cropLogic.FetchSecondCropListByFirstCropId(firstCropPlans.CropTypeID, rb209CountryId);
            if (secondCropList?.Any() == true)
            {
                isSecondCropAllowed = true;
            }
        }

        return isSecondCropAllowed;
    }

    [HttpGet]
    public IActionResult SortOrganicList(string harvestYear, string id, string q, string r, Guid? sessionId)
    {
        _logger.LogTrace("Crop Controller : SortOrganicList() action called");
        int farmId = Convert.ToInt32(_farmDataProtector.Unprotect(id));
        int year = Convert.ToInt32(_farmDataProtector.Unprotect(harvestYear));
        PlanViewModel? model = _cropLogic.GetHarvestYearFromSession(farmId, year);

        if (model == null)
        {
            _logger.LogTrace("Crop Controller : SortOrganicList() - HarvestYearPlan not found in session, redirecting to FarmList");
            return RedirectToDashboard();
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            string decrypt = _cropDataProtector.Unprotect(q);
            switch (decrypt)
            {
                case var d when d == Resource.lblField:
                    model.SortOrganicListOrderByDate = null;
                    model.SortOrganicListOrderByCropType = null;
                    break;

                case var d when d == Resource.lblDate:
                    model.SortOrganicListOrderByFieldName = null;
                    model.SortOrganicListOrderByCropType = null;
                    break;

                case var d when d == Resource.lblCropType:
                    model.SortOrganicListOrderByFieldName = null;
                    model.SortOrganicListOrderByDate = null;
                    break;
            }
            if (!string.IsNullOrWhiteSpace(r))
            {
                r = BindSortOrder(r);
            }
        }
        BindNMPTFarmIdAndNameForNavigation(model);
        _cropLogic.SetHarvestYearToSession(model);
        return Redirect(Url.Action(_harvestYearOverviewActionName, new { year = harvestYear, id = id, s = q, t = _cropDataProtector.Protect(Resource.lblOrganicMaterialApplicationsForSorting), u = r }) + Resource.lblOrganicMaterialApplicationsForSorting);
    }

    private string BindSortOrder(string r)
    {
        string decryptOrderBy = _cropDataProtector.Unprotect(r);
        if (!string.IsNullOrWhiteSpace(decryptOrderBy) && decryptOrderBy == Resource.lblDesc)
        {
            r = _cropDataProtector.Protect(Resource.lblAsc);
        }
        if (!string.IsNullOrWhiteSpace(decryptOrderBy) && decryptOrderBy == Resource.lblAsc)
        {
            r = _cropDataProtector.Protect(Resource.lblDesc);
        }

        return r;
    }

    [HttpGet]
    public IActionResult SortInOrganicList(string harvestYear, string id, string q, string r, Guid? sessionId)
    {
        _logger.LogTrace("Crop Controller : SortInOrganicList() action called");
        int farmId = Convert.ToInt32(_farmDataProtector.Unprotect(id));
        int year = Convert.ToInt32(_farmDataProtector.Unprotect(harvestYear));
        PlanViewModel? model = _cropLogic.GetHarvestYearFromSession(farmId, year);

        if (model == null)
        {
            _logger.LogTrace("Crop Controller : session not found in SortInOrganicList() action");
            return RedirectToDashboard();
        }
        BindNMPTFarmIdAndNameForNavigation(model);

        if (!string.IsNullOrWhiteSpace(q))
        {
            string decrypt = _cropDataProtector.Unprotect(q);
            switch (decrypt)
            {
                case var d when d == Resource.lblField:
                    model.SortInOrganicListOrderByDate = null;
                    model.SortInOrganicListOrderByCropType = null;
                    break;

                case var d when d == Resource.lblDate:
                    model.SortInOrganicListOrderByFieldName = null;
                    model.SortInOrganicListOrderByCropType = null;
                    break;

                case var d when d == Resource.lblCropType:
                    model.SortInOrganicListOrderByFieldName = null;
                    model.SortInOrganicListOrderByDate = null;
                    break;
            }
            if (!string.IsNullOrWhiteSpace(r))
            {
                r = BindSortOrder(r);
            }

        }

        _cropLogic.SetHarvestYearToSession(model);
        return Redirect(Url.Action(_harvestYearOverviewActionName, new { year = harvestYear, id = id, s = q, t = _cropDataProtector.Protect(Resource.lblInorganicFertiliserApplicationsForSorting), u = r }) + Resource.lblInorganicFertiliserApplicationsForSorting);
    }

    [HttpGet]
    public async Task<IActionResult> CropGroupName(Guid? sessionId)
    {
        _logger.LogTrace("Crop Controller : CropGroupName() action called");

        PlanViewModel? model = _cropLogic.GetCropFromSession(sessionId);
        if (model == null)
        {
            _logger.LogTrace("Crop Controller : session not found in CropGroupName() action");
            return RedirectToDashboard();
        }
        BindNMPTFarmIdAndNameForNavigation(model);

        try
        {
            int farmId = Convert.ToInt32(_farmDataProtector.Unprotect(model.EncryptedFarmId));
            bool isCropUpdate = !string.IsNullOrWhiteSpace(model.EncryptedIsCropUpdate);

            var fieldList = await GetFilteredFields(model, farmId, isCropUpdate);
            var selectListItems = MapToSelectList(fieldList);

            await ApplySecondCropRules(model, farmId, isCropUpdate, selectListItems);

            ViewBag.fieldList = selectListItems;
            return View(model);
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Crop Controller : Exception in CropGroupName() action : {Message} : {StackTrace}", ex.Message, ex.StackTrace);
            TempData[_errorOnSelectField] = ex.Message;
            return RedirectToAction(_cropFields, new { sessionId = sessionId });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CropGroupName(PlanViewModel model)
    {
        _logger.LogTrace("Crop Controller : CropGroupName() post action called");
        try
        {
            BindNMPTFarmIdAndNameForNavigation(model);
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            Error? error = null;
            bool isThereAnyPreviousFieldLeft = await IsThereAnyPeriousFieldLeftFilter(model);
            if (!string.IsNullOrWhiteSpace(model.CropGroupName))
            {
                (bool flowControl, IActionResult? value) = await FetchCropGroupNameExist(model, error, isThereAnyPreviousFieldLeft);
                if (!flowControl && value != null)
                {
                    return value;
                }
            }

            for (int i = 0; i < model.Crops.Count; i++)
            {
                model.Crops[i].CropGroupName = model.CropGroupName;
            }

            _cropLogic.SetCropToSession(model);
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Crop Controller : Exception in CropGroupName() post action : {Message} : {StackTrace}", ex.Message, ex.StackTrace);
            TempData["CropGroupNameError"] = ex.Message;
            return RedirectToAction(_cropGroupName, new { sessionId = model.SessionId });
        }

        if (model.IsCheckAnswer && (!model.IsCropGroupChange) && (!model.IsCropTypeChange) && (!model.IsAnyChangeInField))
        {
            return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
        }

        if (model.CropGroupId == (int)NMP.Commons.Enums.CropGroup.Grass)
        {
            if (model.FarmRB209CountryID == (int)NMP.Commons.Enums.RB209Country.Scotland)
            {
                return RedirectToAction(_isPermanentSward, new { sessionId = model.SessionId });
            }
            return RedirectToAction(_currentSwardActionName, new { sessionId = model.SessionId });
        }
        if (model.CropTypeID == (int)NMP.Commons.Enums.CropTypes.UncroppedOrFallow)
        {
            return RedirectToAction(_cropInfoOne, new { sessionId = model.SessionId });
        }
        return RedirectToAction("VarietyName", new { sessionId = model.SessionId });
    }

    private async Task<(bool flowControl, IActionResult? value)> FetchCropGroupNameExist(PlanViewModel model, Error? error, bool isThereAnyPreviousFieldLeft)
    {
        if (string.IsNullOrWhiteSpace(model.EncryptedIsCropUpdate) || (!isThereAnyPreviousFieldLeft) || (model.IsFieldToBeRemoved.HasValue && model.IsFieldToBeRemoved.Value))
        {
            (List<HarvestYearPlanResponse> harvestYearPlanResponses, error) = await _cropLogic.FetchHarvestYearPlansByFarmId(model.Year.Value, Convert.ToInt32(_farmDataProtector.Unprotect(model.EncryptedFarmId)));
            if (error == null && harvestYearPlanResponses.Count > 0)
            {
                bool cropGroupNameExists = harvestYearPlanResponses
                   .Any(harvest =>
                   !string.IsNullOrEmpty(harvest.CropGroupName) && harvest.CropGroupName.Equals(model.CropGroupName)
                   && harvest.Year == model.Year);

                if (cropGroupNameExists)
                {
                    ModelState.AddModelError(_cropGroupName, Resource.lblThisCropGroupNameAlreadyExists);
                    return (flowControl: false, value: View(model));
                }
            }
        }
        else if (!string.IsNullOrWhiteSpace(model.EncryptedIsCropUpdate) && model.Crops != null && model.Crops.Count > 0)
        {
            string cropIds = string.Join(",", model.Crops.Select(x => x.ID));
            (bool groupNameExist, error) = await _cropLogic.IsCropsGroupNameExistForUpdate(cropIds, model.CropGroupName, model.Year.Value, Convert.ToInt32(_farmDataProtector.Unprotect(model.EncryptedFarmId)));
            if (string.IsNullOrWhiteSpace(error?.Message) && groupNameExist)
            {
                ModelState.AddModelError(_cropGroupName, Resource.lblThisCropGroupNameAlreadyExists);
                return (flowControl: false, value: View(model));
            }
        }

        return (flowControl: true, value: null);
    }

    private async Task<bool> IsThereAnyPeriousFieldLeftFilter(PlanViewModel model)
    {
        bool isThereAnyPreviousFieldLeft = false;
        if (!string.IsNullOrWhiteSpace(model.EncryptedIsCropUpdate))
        {
            int farmId = Convert.ToInt32(_farmDataProtector.Unprotect(model.EncryptedFarmId));
            (List<HarvestYearPlanResponse> crops, _) = await _cropLogic.FetchHarvestYearPlansByFarmId(model.Year.Value, farmId);
            if (crops.Count > 0)
            {
                List<string> fieldIds = crops.Where(x => x.CropGroupName == model.PreviousCropGroupName).Select(x => x.FieldID.ToString()).ToList();
                if (fieldIds.Count > 0 && fieldIds.Any(fieldId => model.FieldList.Contains(fieldId)))
                {
                    isThereAnyPreviousFieldLeft = true;
                }
            }
        }

        return isThereAnyPreviousFieldLeft;
    }

    [HttpGet]
    public async Task<IActionResult> RemoveCrop(string? q, string? r = null, string? t = null, string? u = null, string? v = null, string? w = null, Guid? sessionId = null)
    {
        _logger.LogTrace("Crop Controller : RemoveCrop() action called");
        PlanViewModel? model = _cropLogic.GetCropFromSession(sessionId) ?? new PlanViewModel();
        try
        {
            if (string.IsNullOrWhiteSpace(q) && string.IsNullOrWhiteSpace(r))
            {
                _logger.LogTrace("Crop Controller : session not found in RemoveCrop() action");
                return RedirectToDashboard();
            }

            if (!string.IsNullOrWhiteSpace(v))
            {
                model.EncryptedFarmId = v;

            }
            model = await BindCropDataForRemove(q, r, t, u, w, model);
            ViewBag.EncryptedCropType = q;
            if (!string.IsNullOrWhiteSpace(r))
            {
                ViewBag.EncryptedCropGroupName = r;
            }
            BindNMPTFarmIdAndNameForNavigation(model);

            _cropLogic.SetCropToSession(model);
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Crop Controller : Exception in RemoveCrop() action : {Message} : {StackTrace}", ex.Message, ex.StackTrace);
            if (model.IsComingFromRecommendation == null || (model.IsComingFromRecommendation.HasValue && (!model.IsComingFromRecommendation.Value)))
            {
                TempData[_errorCreatePlan] = ex.Message;
                return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
            }
            else
            {
                TempData["NutrientRecommendationsError"] = ex.Message;
                return RedirectToAction(_recommendationsActionName, new { q = v, r = t, s = w, sessionId = sessionId });
            }
        }
        return View(model);
    }
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveCrop(PlanViewModel model)
    {
        _logger.LogTrace("Crop Controller : RemoveCrop() post action called");
        try
        {

            ValidateRemoveAction(model);
            BindNMPTFarmIdAndNameForNavigation(model);

            if (!ModelState.IsValid)
            {
                return View("RemoveCrop", model);
            }

            if (!model.RemoveCrop.Value)
            {
                return await RedirectForRemoveCrop(model, false, null);
            }
            else
            {
                (List<HarvestYearPlanResponse>? harvestYearPlanResponse, _) = await _cropLogic.FetchHarvestYearPlansByFarmId(model.Year.Value, Convert.ToInt32(_farmDataProtector.Unprotect(model.EncryptedFarmId)));
                if (harvestYearPlanResponse.Any())
                {
                    harvestYearPlanResponse = FilterHarvestYearPlanResponseList(model, harvestYearPlanResponse);
                    if (harvestYearPlanResponse.Any())
                    {
                        List<int> cropIds = harvestYearPlanResponse.Select(x => x.CropID).ToList();
                        (_, Error? error) = await _cropLogic.RemoveCropPlan(cropIds);
                        if (error != null && !string.IsNullOrWhiteSpace(error.Message))
                        {
                            TempData["RemoveGroupError"] = error.Message;
                            return View(model);
                        }
                        _cropLogic.RemoveCropSession(model.SessionId);
                        _cropLogic.RemoveCropDataBeforeUpdateFromSession(model.SessionId);
                        return await RedirectForRemoveCrop(model, true, harvestYearPlanResponse);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Crop Controller : Exception in RemoveCrop() post action : {Message} : {StackTrace}", ex.Message, ex.StackTrace);
            TempData["RemoveGroupError"] = ex.Message;
        }
        return View(model);
    }
    private static List<HarvestYearPlanResponse> FilterHarvestYearPlanResponseList(PlanViewModel model, List<HarvestYearPlanResponse> harvestYearPlanResponse)
    {
        bool isNotComingFromRecommendation = model.IsComingFromRecommendation == null || (model.IsComingFromRecommendation.HasValue && (!model.IsComingFromRecommendation.Value));

        harvestYearPlanResponse = harvestYearPlanResponse.Where(x => x.CropGroupName == model.PreviousCropGroupName).ToList();

        if (!isNotComingFromRecommendation)
        {
            harvestYearPlanResponse = harvestYearPlanResponse.Where(x => x.FieldID == model.FieldID &&
            x.CropOrder == model.CropOrder.Value).ToList();
        }
        return harvestYearPlanResponse;
    }
    private void ValidateRemoveAction(PlanViewModel model)
    {
        if (model.RemoveCrop == null)
        {
            ModelState.AddModelError("RemoveCrop", Resource.MsgSelectAnOptionBeforeContinuing);
        }
    }
    private async Task<IActionResult> RedirectForRemoveCrop(PlanViewModel model, bool isRemove, List<HarvestYearPlanResponse>? harvestYearPlanResponse)
    {
        if (!isRemove)
        {
            if (model.IsComingFromRecommendation != null && model.IsComingFromRecommendation.Value)
            {
                return RedirectToAction(_recommendationsActionName, new { q = model.EncryptedFarmId, r = model.EncryptedFieldId, s = model.EncryptedHarvestYear, sessionId = model.SessionId });
            }

            return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });

        }
        else
        {
            return await RedirectOnRemoveSucces(model, harvestYearPlanResponse);
        }
    }

    private async Task<IActionResult> RedirectOnRemoveSucces(PlanViewModel model, List<HarvestYearPlanResponse> harvestYearPlanResponse)
    {
        string successMsg = string.Format(Resource.MsgCropGroupNameRemoves, model.CropGroupName);
        string successMsgForCrop = _cropDataProtector.Protect(successMsg);
        string successMsgForFarm = _farmDataProtector.Protect(successMsg);
        string successMsgContent2 = string.Format(Resource.lblCropTypeNameRemoveFromFieldName, model.CropType, model.FieldName);
        string successMsgContent2ForFarm = _farmDataProtector.Protect(successMsgContent2);
        string successMsgContent2ForCrop = _cropDataProtector.Protect(successMsgContent2);
        int decryptedFarmId = Convert.ToInt32(_farmDataProtector.Unprotect(model.EncryptedFarmId));
        bool isNotComingFromRecommendation = (model.IsComingFromRecommendation == null || (model.IsComingFromRecommendation.HasValue && (!model.IsComingFromRecommendation.Value)));
        (harvestYearPlanResponse, _) = await _cropLogic.FetchHarvestYearPlansByFarmId(model.Year.Value, decryptedFarmId);
        if (harvestYearPlanResponse.Count > 0)
        {
            return RedirectToAction(_harvestYearOverviewActionName, new { Id = model.EncryptedFarmId, year = model.EncryptedHarvestYear, q = Resource.lblTrue, r = isNotComingFromRecommendation ? successMsgForCrop : successMsgContent2ForCrop, sessionId = model.SessionId });
        }
        else
        {
            List<PlanSummaryResponse> planSummaryResponse = await _cropLogic.FetchPlanSummaryByFarmId(decryptedFarmId, 0);
            if (planSummaryResponse != null && planSummaryResponse.Count > 0)
            {
                return RedirectToAction(_plansAndRecordsOverviewActionName, "Crop", new { id = model.EncryptedFarmId, year = _farmDataProtector.Protect(model.Year.ToString()), q = isNotComingFromRecommendation ? successMsgForCrop : successMsgContent2ForCrop, sessionId = model.SessionId });
            }
            return RedirectToAction(_farmSummaryActionName, "Farm", new { id = model.EncryptedFarmId, q = _farmDataProtector.Protect(Resource.lblTrue), r = isNotComingFromRecommendation ? successMsgForFarm : successMsgContent2ForFarm, sessionId = model.SessionId });

        }
    }

    private async Task<PlanViewModel> BindCropDataForRemove(string? q, string? r, string? t, string? u, string? w, PlanViewModel model)
    {
        if (!string.IsNullOrWhiteSpace(w))
        {
            model.EncryptedHarvestYear = w;
            model.Year = Convert.ToInt32(_farmDataProtector.Unprotect(w));
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            model.CropType = _cropDataProtector.Unprotect(q);

        }
        if (!string.IsNullOrWhiteSpace(r))
        {
            model.CropGroupName = _cropDataProtector.Unprotect(r);
        }

        if (!string.IsNullOrWhiteSpace(t))
        {
            model.EncryptedFieldId = t;
            model.FieldID = Convert.ToInt32(_fieldDataProtector.Unprotect(t));
            Field field = await _fieldLogic.FetchFieldByFieldId(model.FieldID.Value);
            model.FieldName = field.Name;
        }
        if (!string.IsNullOrWhiteSpace(u))
        {
            model.IsComingFromRecommendation = true;
            model.CropOrder = Convert.ToInt32(_cropDataProtector.Unprotect(u));
        }
        else
        {
            model.IsComingFromRecommendation = null;
        }
        return model;
    }



    [HttpGet]
    public async Task<IActionResult> UpdateExcessOrWinterRainfall(string q, string r, Guid? sessionId)
    {
        _logger.LogTrace("Crop Controller : UpdateExcessOrWinterRainfall() action called");
        PlanViewModel model = _cropLogic.GetExcessWinterRainfallFromSession(sessionId) ?? new PlanViewModel();
        if (!string.IsNullOrWhiteSpace(q))
        {
            model.EncryptedFarmId = q;
            model.FarmID = Convert.ToInt32(_farmDataProtector.Unprotect(q));

            (FarmResponse? farm, _) = await _farmLogic.FetchFarmByIdAsync(model.FarmID.Value);
            if (farm != null)
            {
                model.FarmName = farm.Name;
                model.FarmRB209CountryID = farm.RB209CountryID;
            }
            _cropLogic.SetExcessWinterRainfallToSession(model);
        }
        if (!string.IsNullOrWhiteSpace(r))
        {
            model.EncryptedHarvestYear = r;
            model.Year = Convert.ToInt32(_farmDataProtector.Unprotect(r));
            _cropLogic.SetExcessWinterRainfallToSession(model);
        }
        if (!string.IsNullOrWhiteSpace(q) && !string.IsNullOrWhiteSpace(r))
        {
            _cropLogic.RemoveHarvestYearFromSession(model.FarmID ?? 0, model.Year ?? 0);
            (ExcessRainfalls excessRainfalls, _) = await _farmLogic.FetchExcessRainfallsAsync(model.FarmID.Value, model.Year.Value);
            if (excessRainfalls.WinterRainfall != null)
            {
                model.IsExcessOrWinterRainfallUpdated = true;
                await BindExcessRainfallDataForHarvestYearOverviewPage(model, excessRainfalls);
            }
            else
            {
                model.IsExcessOrWinterRainfallUpdated = false;
            }
            _cropLogic.SetExcessWinterRainfallToSession(model);
        }
        BindNMPTFarmIdAndNameForNavigation(model);
        try
        {
            return View("UpdateExcessOrWinterRainfall", model);
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Crop Controller : Exception in UpdateExcessOrWinterRainfall() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData[_errorOnHarvestYearOverview] = ex.Message;
            return RedirectToAction(_harvestYearOverviewActionName, new { Id = model.EncryptedFarmId, year = model.EncryptedHarvestYear, sessionId = sessionId });
        }


    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult UpdateExcessOrWinterRainfall(PlanViewModel model)
    {
        _logger.LogTrace("Crop Controller : UpdateExcessOrWinterRainfall() post action called");
        BindNMPTFarmIdAndNameForNavigation(model);
        if (!ModelState.IsValid)
        {
            return View(model);
        }
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> ExcessWinterRainfall(Guid? sessionId)
    {
        _logger.LogTrace("Crop Controller : ExcessWinterRainfall() action called");
        PlanViewModel? model = _cropLogic.GetExcessWinterRainfallFromSession(sessionId);

        try
        {
            if (model == null)
            {
                _logger.LogTrace("Crop Controller : session not found in ExcessWinterRainfall() action");
                return RedirectToDashboard();
            }
            BindNMPTFarmIdAndNameForNavigation(model);

            (List<CommonResponse> excessWinterRainfallOption, Error error) = await _farmLogic.FetchExcessWinterRainfallOptionAsync();
            if (string.IsNullOrWhiteSpace(error?.Message) && excessWinterRainfallOption.Count > 0)
            {
                var SelectListItem = excessWinterRainfallOption.Select(f => new SelectListItem
                {
                    Value = f.Id.ToString(),
                    Text = f.Name
                }).ToList();

                ViewBag.ExcessRainFallOptions = SelectListItem;
            }
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Crop Controller : Exception in ExcessWinterRainfall() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["UpdateExcessOrWinterRainfallError"] = ex.Message;
            return RedirectToAction("UpdateExcessOrWinterRainfall", new { sessionId = sessionId });
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ExcessWinterRainfall(PlanViewModel model)
    {
        _logger.LogTrace("Crop Controller : ExcessWinterRainfall() post action called");
        try
        {
            if (model.ExcessWinterRainfallId == null)
            {
                ModelState.AddModelError("ExcessWinterRainfallId", Resource.MsgSelectAnOptionBeforeContinuing);
            }
            BindNMPTFarmIdAndNameForNavigation(model);
            if (!ModelState.IsValid)
            {
                (List<CommonResponse> excessWinterRainfallOption, Error error) = await _farmLogic.FetchExcessWinterRainfallOptionAsync();
                if (string.IsNullOrWhiteSpace(error?.Message) && excessWinterRainfallOption.Count > 0)
                {
                    var SelectListItem = excessWinterRainfallOption.Select(f => new SelectListItem
                    {
                        Value = f.Id.ToString(),
                        Text = f.Name
                    }).ToList();

                    ViewBag.ExcessRainFallOptions = SelectListItem;

                }
                return View(model);
            }
            _cropLogic.SetExcessWinterRainfallToSession(model);
            return RedirectToAction("ExcessOrWinterRainfallCheckAnswer", new { sessionId = model.SessionId });
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Crop Controller : Exception in ExcessWinterRainfall() post action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["ExcessWinterRainfallError"] = ex.Message;
            return View(model);
        }
    }

    [HttpGet]
    public IActionResult IsWinterRainfallMoreThan450(Guid? sessionId)
    {
        _logger.LogTrace("Crop Controller : IsWinterRainfallMoreThan450() action called");
        PlanViewModel? model = _cropLogic.GetExcessWinterRainfallFromSession(sessionId);

        try
        {
            if (model == null)
            {
                _logger.LogTrace("Crop Controller : session not found in IsWinterRainfallMoreThan450() action");
                return RedirectToDashboard();
            }
            BindNMPTFarmIdAndNameForNavigation(model);

        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Crop Controller : Exception in IsWinterRainfallMoreThan450() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["UpdateExcessOrWinterRainfallError"] = ex.Message;
            return RedirectToAction("UpdateExcessOrWinterRainfall", new { sessionId = sessionId });
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult IsWinterRainfallMoreThan450(PlanViewModel model)
    {
        _logger.LogTrace("Crop Controller : IsWinterRainfallMoreThan450() post action called");

        if (model.IsWinterRainfallMoreThan450 == null)
        {
            ModelState.AddModelError("IsWinterRainfallMoreThan450", Resource.MsgSelectAnOptionBeforeContinuing);
        }
        else if (model.IsWinterRainfallMoreThan450.Value)
        {
            model.WinterRainfallName = Resource.lbl450OrMore;
        }
        else
        {
            model.WinterRainfallName = Resource.lblLessThan450;
        }
        BindNMPTFarmIdAndNameForNavigation(model);
        try
        {

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            _cropLogic.SetExcessWinterRainfallToSession(model);
            return RedirectToAction("ExcessOrWinterRainfallCheckAnswer", new { sessionId = model.SessionId });
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Crop Controller : Exception in IsWinterRainfallMoreThan450() post action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["IsWinterRainfallMoreThan450Error"] = ex.Message;
            return View(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> ExcessOrWinterRainfallCheckAnswer(Guid? sessionId)
    {
        _logger.LogTrace("Crop Controller : ExcessOrWinterRainfallCheckAnswer() action called");
        PlanViewModel? model = _cropLogic.GetExcessWinterRainfallFromSession(sessionId);

        try
        {
            if (model == null)
            {
                _logger.LogTrace("Crop Controller : session not found in ExcessOrWinterRainfallCheckAnswer() action");
                return RedirectToDashboard();
            }
            BindNMPTFarmIdAndNameForNavigation(model);

            if (model.FarmRB209CountryID != (int)NMP.Commons.Enums.RB209Country.Scotland)
            {
                (CommonResponse commonResponse, Error error) = await _farmLogic.FetchExcessWinterRainfallOptionByIdAsync(model.ExcessWinterRainfallId.Value);
                if (error?.Message == null && commonResponse != null)
                {
                    model.ExcessWinterRainfallName = commonResponse.Name;
                    model.ExcessWinterRainfallValue = commonResponse.Value;
                }
            }
            model.IsExcessOrWinterRainfallCheckAnswer = true;
            _cropLogic.SetExcessWinterRainfallToSession(model);
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Crop Controller : Exception in ExcessOrWinterfallCheckAnswer() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["ExcessWinterRainfallError"] = ex.Message;
            return RedirectToAction("ExcessWinterRainfall", new { sessionId = sessionId });
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ExcessOrWinterRainfallCheckAnswer(PlanViewModel model)
    {
        _logger.LogTrace("Crop Controller : ExcessOrWinterRainfallCheckAnswer() action called");

        try
        {
            BindNMPTFarmIdAndNameForNavigation(model);
            if (!ModelState.IsValid)
            {
                return View(model);
            }
            model = _cropLogic.GetExcessWinterRainfallFromSession(model.SessionId);
            if (model == null)
            {
                _logger.LogTrace("Crop Controller :ExcessWinterRainfall session not found in ExcessOrWinterRainfallCheckAnswer() post action");
                return RedirectToDashboard();
            }

            string successMsg = string.Format(Resource.MsgAddExcessWinterRainfallContentOne, model.Year.Value);
            if (model.FarmRB209CountryID == (int)NMP.Commons.Enums.RB209Country.Scotland)
            {
                successMsg = string.Format(Resource.MsgAddWinterRainfallContentOne, model.Year.Value);
                model.ExcessWinterRainfallValue = (model.IsWinterRainfallMoreThan450.HasValue && model.IsWinterRainfallMoreThan450.Value) ? 500 : 400;
            }
            int userId = Convert.ToInt32(HttpContext.User.FindFirst("UserId")?.Value);
            var excessRainfalls = new ExcessRainfalls
            {
                FarmID = Convert.ToInt32(_farmDataProtector.Unprotect(model.EncryptedFarmId)),
                Year = model.Year,
                ExcessRainfall = 0,
                WinterRainfall = model.ExcessWinterRainfallValue,
                CreatedOn = DateTime.Now,
                CreatedByID = userId
            };

            string jsonData = JsonConvert.SerializeObject(excessRainfalls);
            (ExcessRainfalls? excessRainfall, Error? error) = await _farmLogic.AddExcessWinterRainfallAsync(Convert.ToInt32(_farmDataProtector.Unprotect(model.EncryptedFarmId)), model.Year.Value, jsonData, model.IsExcessOrWinterRainfallUpdated.Value);
            if (excessRainfall != null)
            {
                _cropLogic.RemoveExcessWinterRainfallFromSession(model.SessionId);
                return RedirectToAction(_harvestYearOverviewActionName, new { Id = model.EncryptedFarmId, year = model.EncryptedHarvestYear, q = Resource.lblTrue, r = _cropDataProtector.Protect(successMsg), v = _cropDataProtector.Protect(string.Format(Resource.MsgAddExcessWinterRainfallContentSecond, model.Year.Value)), sessionId = model.SessionId });
            }
            else
            {
                TempData["ExcessOrWinterRainfallCheckAnswerError"] = error?.Message;
                return View(model);
            }
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Crop Controller : Exception in ExcessOrWinterRainfallCheckAnswer() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["ExcessOrWinterRainfallCheckAnswerError"] = ex.Message;
            return View(model);
        }
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateCrop(PlanViewModel model)
    {
        _logger.LogTrace("Crop Controller : UpdateCrop() post action called");
        try
        {
            Error? error = null;

            int userId = Convert.ToInt32(HttpContext.User.FindFirst("UserId")?.Value);
            await ValidateCropData(model);
            if (!ModelState.IsValid)
            {
                model = await BindModelInvalidPropertiesForCheckAnswer(model, true);
                (model, _) = await BindGrassProperties(model);

                ViewData["ModelStateErrors"] = ModelState;
                return View(_checkAnswerActionName, model);
            }


            if (model.Crops != null && model.Crops.Count > 0)
            {
                if (string.IsNullOrWhiteSpace(model.Variety))
                {
                    model.Variety = null;
                }

                List<CropData> cropEntries = await BindCropDataForUpdate(model, userId);
                cropEntries = await BindCropForDelete(model, cropEntries);

                CropDataWrapper cropDataWrapper = new CropDataWrapper
                {
                    Crops = cropEntries
                };
                string jsonData = JsonConvert.SerializeObject(cropDataWrapper);
                (bool success, error) = await _cropLogic.MergeCrop(jsonData);
                if (!success || !string.IsNullOrWhiteSpace(error?.Message))
                {
                    TempData[_errorCreatePlan] = Resource.MsgWeCouldNotCreateYourPlanPleaseTryAgainLater;
                    return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
                }

                model.EncryptedHarvestYear = _farmDataProtector.Protect(model.Year.ToString());
                _cropLogic.RemoveCropSession(model.SessionId);

                if (model.IsComingFromRecommendation == true)
                {
                    return RedirectToAction(_recommendationsActionName, new
                    {
                        q = model.EncryptedFarmId,
                        r = model.EncryptedFieldId,
                        s = model.EncryptedHarvestYear,
                        t = _cropDataProtector.Protect(Resource.lblCropPlanUpdated)
                    });
                }

                return RedirectToAction(_harvestYearOverviewActionName, new
                {
                    id = model.EncryptedFarmId,
                    year = model.EncryptedHarvestYear,
                    q = Resource.lblTrue,
                    r = _cropDataProtector.Protect(Resource.lblCropPlanUpdated),
                    sessionId = model.SessionId,
                    v = _cropDataProtector.Protect(Resource.lblSelectAFieldToSeeItsUpdatedRecommendations)
                });

            }
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Crop Controller : Exception in UpdateCrop() post action : {Message} : {StackTrace}", ex.Message, ex.StackTrace);
            TempData[_errorCreatePlan] = ex.Message;
            return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
        }
        return View(model);
    }
    private async Task<List<CropData>> BindCropForDelete(PlanViewModel model, List<CropData> cropEntries)
    {
        int farmId = Convert.ToInt32(_farmDataProtector.Unprotect(model.EncryptedFarmId));

        var (plans, _) = await _cropLogic.FetchHarvestYearPlansByFarmId(model.Year.Value, farmId);

        if (plans.Count == 0 || !string.IsNullOrWhiteSpace(model.EncryptedFieldId))
            return cropEntries;

        var filteredPlans = plans
            .Where(x => x.CropGroupName == model.PreviousCropGroupName)
            .ToList();

        //filter fieldIds that we uncheck
        var removableFields = filteredPlans
            .Where(f => !model.FieldList.Contains(f.FieldID.ToString()))
            .ToList();

        foreach (var plan in removableFields)
        {
            var crop = new Crop
            {
                ID = plan.CropID,
                FieldID = plan.FieldID,
                FieldType = model.CropGroupId == (int)NMP.Commons.Enums.CropGroup.Grass ? (int)NMP.Commons.Enums.FieldType.Grass : (int)NMP.Commons.Enums.FieldType.Arable,
                IsBasePlan = false,
                Year = plan.Year,
                Confirm = false,
                CropOrder = plan.CropOrder,
                IsDeleted = true
            };

            var cropEntry = new CropData
            {
                Crop = crop,
                ManagementPeriods = new List<ManagementPeriod>
            {
                new ManagementPeriod
                {
                    CropID = plan.CropID,
                    Defoliation = 1,
                    Utilisation1ID = 2
                }
            }
            };

            cropEntries.Add(cropEntry);
        }

        return cropEntries;
    }
    private async Task<List<CropData>> BindCropDataForUpdate(PlanViewModel model, int userId)
    {
        List<CropData> cropEntries = new List<CropData>();
        int lastGroupNumber = await BindLastGroupName(model);
        foreach (Crop crop in model.Crops)
        {
            crop.IsBasePlan = false;

            crop.CropGroupName = string.IsNullOrWhiteSpace(model.CropGroupName)
            ? string.Format(Resource.lblCropGroupWithCounter, lastGroupNumber + 1)
            : model.CropGroupName;
            List<ManagementPeriod> managementPeriods = new List<ManagementPeriod>();

            CropData cropEntry = await BindCropForUpdate(model, userId, crop, managementPeriods);
            cropEntries.Add(cropEntry);
        }
        return cropEntries;
    }

    private async Task<CropData> BindCropForUpdate(PlanViewModel model, int userId, Crop crop, List<ManagementPeriod> managementPeriods)
    {
        if (model.CropGroupId != (int)NMP.Commons.Enums.CropGroup.Grass)
        {
            managementPeriods.Add(new ManagementPeriod
            {
                Defoliation = 1,
                Utilisation1ID = 2
            });
        }
        else if (model.CropGroupId == (int)NMP.Commons.Enums.CropGroup.Grass)
        {
            (crop, managementPeriods) = await BindGrassDataForUpdate(model, userId, crop);

        }

        crop.FieldName = null;
        crop.EncryptedCounter = null;
        crop.FieldType = model.CropGroupId == (int)NMP.Commons.Enums.CropGroup.Grass ? (int)NMP.Commons.Enums.FieldType.Grass : (int)NMP.Commons.Enums.FieldType.Arable;

        CropData cropEntry = new CropData
        {
            Crop = crop,
            ManagementPeriods = managementPeriods
        };
        return cropEntry;

    }
    private async Task<(Crop, List<ManagementPeriod>)> BindGrassDataForUpdate(PlanViewModel model, int userId, Crop crop)
    {
        crop.CropTypeID = model.CropTypeID;
        crop.CropInfo1 = model.CropInfo1;
        crop.CropInfo2 = model.CropInfo2;
        crop.DefoliationSequenceID = model.DefoliationSequenceId;
        crop.SwardTypeID = model.SwardTypeId;
        crop.SwardManagementID = model.SwardManagementId;
        crop.PotentialCut = model.PotentialCut;
        crop.Establishment = model.GrassSeason ?? 0;
        crop.IsPermanentSward = model.IsPermanentSward;
        crop.IsDefaultFreshWeightYield = model.FreshWeightYieldsPerField?.FirstOrDefault(x => x.FieldId == crop.FieldID)?.IsFreshWeightYieldsDefault;


        (crop, string defoliationSequence) = await BindDataForGrass(model, crop);

        List<ManagementPeriod> managementPeriods = UseDefoliationSequence(model)
            ? BuildPeriodsFromDefoliationSequence(crop, model, defoliationSequence, userId)
            : BuildPeriodsFromFreshWeightYields(crop, model, userId);

        return (crop, managementPeriods);
    }

    private List<ManagementPeriod> BindManageperiodListForGrass(PlanViewModel model, int userId, Crop crop, List<ManagementPeriod> managementPeriodList, string defoliationSequence, ref int defoliation, ref int utilisation1)
    {
        List<ManagementPeriod> managementPeriods = new List<ManagementPeriod>();
        if (defoliationSequence != null)
        {
            foreach (char c in defoliationSequence)
            {
                utilisation1 = BindUtilisation1(c);
                managementPeriods.Add(new ManagementPeriod
                {
                    Defoliation = defoliation,
                    Utilisation1ID = utilisation1,
                    Yield = (crop.Yield ?? 0) / model.PotentialCut
                });
                if (managementPeriodList != null && managementPeriodList.Any() && crop.ID != null)
                {
                    foreach (var managementPeriod in managementPeriods)
                    {
                        managementPeriod.ModifiedOn = DateTime.Now;
                        managementPeriod.ModifiedByID = userId;
                    }
                }
                defoliation++;
            }
        }
        return managementPeriods;
    }

    private List<ManagementPeriod> BindNonGrassDataForUpdate()
    {
        return new List<ManagementPeriod>
    {
        new ManagementPeriod
        {
            Defoliation = 1,
            Utilisation1ID = 2
        }
    };
    }

    private async Task ValidateCropData(PlanViewModel model)
    {
        if (model != null)
        {
            int otherGroupId = (int)NMP.Commons.Enums.CropGroup.Other;
            int cerealsGroupId = (int)NMP.Commons.Enums.CropGroup.Cereals;
            int i = 0;
            ValidateSowingDate(model, i, otherGroupId);
            if (model.CropTypeID != (int)NMP.Commons.Enums.CropTypes.Grass)
            {
                await ValidateYieldForCheckAsnwer(model, otherGroupId);
            }

            if (model.CropTypeID == null)
            {
                ModelState.AddModelError("CropTypeID", Resource.MsgMainCropTypeNotSet);
            }
            await ValidateCropInfoOne(model, otherGroupId);



            if (model.CropInfo2 == null && model.CropGroupId == cerealsGroupId)
            {
                ModelState.AddModelError("CropInfo2", string.Format(Resource.MsgCropInfo2NotSet, model.CropGroupId == otherGroupId ? model.OtherCropName : model.CropType));
            }

            if (model.CropTypeID == (int)NMP.Commons.Enums.CropTypes.Grass)
            {
                ValidateGrassProperties(model);
            }
        }
    }
    private async Task ValidateCropInfoOne(PlanViewModel model, int otherGroupId)
    {
        string? cropInfoOneQuestion = string.Empty;
        if (model.CropTypeID != null && model.CropGroupId != (int)NMP.Commons.Enums.CropGroup.Other && model.CropGroupId != (int)NMP.Commons.Enums.CropGroup.Grass)
        {
            cropInfoOneQuestion = await _cropLogic.FetchCropInfoOneQuestionByCropTypeId(model.CropTypeID ?? 0, model.FarmRB209CountryID ?? 1);
            if (!string.IsNullOrWhiteSpace(cropInfoOneQuestion))
            {
                ViewBag.CropInfoOneQuestion = (model.CropTypeID == (int)NMP.Commons.Enums.CropTypes.BulbOnions || model.CropTypeID == (int)NMP.Commons.Enums.CropTypes.SaladOnions) ? string.Format(cropInfoOneQuestion, model.CropType) : cropInfoOneQuestion;
            }
        }
        if (model.CropInfo1 == null && model.CropGroupId != otherGroupId && model.CropGroupId != (int)NMP.Commons.Enums.CropGroup.Grass)
        {
            ModelState.AddModelError("CropInfo1", $"{cropInfoOneQuestion} {Resource.lblNotSet.ToLower()}");
        }


    }
    private void ValidateSowingDate(PlanViewModel model, int i, int otherGroupId)
    {

        foreach (var crop in model.Crops)
        {
            if (crop.SowingDate == null)
            {
                if (model.SowingDateQuestion == (int)NMP.Commons.Enums.SowingDateQuestion.YesIHaveASingleDateForAllTheseFields)
                {
                    ModelState.AddModelError(string.Concat(_cropPrefix, i, "].SowingDate"), string.Format(Resource.lblSowingSingleDateNotSet, model.CropGroupId == otherGroupId ? model.OtherCropName : model.CropType));
                    break;
                }
                else if (model.SowingDateQuestion == (int)NMP.Commons.Enums.SowingDateQuestion.YesIHaveDifferentDatesForEachOfTheseFields)
                {
                    ModelState.AddModelError(string.Concat(_cropPrefix, i, "].SowingDate"), string.Format(Resource.lblSowingDiffrentDateNotSet, model.CropGroupId == otherGroupId ? model.OtherCropName : model.CropType, crop.FieldName));
                }
            }
            i++;
        }

    }
    private async Task ValidateYieldForCheckAsnwer(PlanViewModel model, int otherGroupId)
    {

        int i = 0;

        decimal defaultYield = await _cropLogic.FetchCropTypeDefaultYieldByCropTypeId(
            model.CropTypeID.Value,
            model.CountryId == (int)NMP.Commons.Enums.FarmCountry.Scotland);

        foreach (var crop in model.Crops)
        {
            if (crop.Yield == null && defaultYield == 0)
            {
                if (model.YieldQuestion == (int)NMP.Commons.Enums.YieldQuestion.EnterASingleFigureForAllTheseFields)
                {
                    ModelState.AddModelError(
                        $"Crops[{i}].Yield",
                        string.Format(Resource.lblWhatIsTheExpectedYieldForSingleNotSet,
                        model.CropGroupId == otherGroupId ? model.OtherCropName : model.CropType));

                    break;
                }
                else if (model.YieldQuestion == (int)NMP.Commons.Enums.YieldQuestion.EnterDifferentFiguresForEachField)
                {
                    ValidateDifferentYieldMessage(model, otherGroupId, crop, i);
                }
            }

            i++;
        }

    }
    private void ValidateDifferentYieldMessage(PlanViewModel model, int otherGroupId, Crop crop, int i)
    {
        ModelState.AddModelError(
                       $"Crops[{i}].Yield",
                       string.Format(Resource.lblWhatIsTheDifferentExpectedYieldNotSet,
                       model.CropGroupId == otherGroupId ? model.OtherCropName : model.CropType,
                       crop.FieldName));
    }
    private void ValidateGrassProperties(PlanViewModel model)
    {
        if (model.SwardManagementId == null)
        {
            ModelState.AddModelError("SwardManagementId", string.Format(_twoParamStringFormat, string.Format(Resource.lblHowWillTheseFieldsBeManaged, (model.FieldList.Count == 1 ? model.Crops[0].FieldName : Resource.lblTheseFields)), Resource.lblNotSet));
        }
        ValidatePotentialCut(model);

        ValidateSwardTypeDefoliationOrSeason(model);
        if ((model.CropTypeID == (int)NMP.Commons.Enums.CropTypes.Grass && model.SwardTypeId == (int)NMP.Commons.Enums.SwardType.Grass))
        {
            ValidateGrassYield(model);
        }
        TempData["ModelStateErrorForGrass"] = true;
    }
    private void ValidatePotentialCut(PlanViewModel model)
    {
        if (model.PotentialCut == null)
        {
            string fieldText = (model.FieldList != null && model.FieldList.Count == 1) ? model.Crops[0]?.FieldName ?? string.Empty : Resource.lblTheseFields;

            string resourceText = model.SwardManagementId switch
            {
                (int)NMP.Commons.Enums.SwardManagement.GrazedOnly => Resource.lblHowManyGrazingsWillYouHaveInTheseFields,

                (int)NMP.Commons.Enums.SwardManagement.CutForSilageOnly => Resource.lblHowManyCutsWillYouHaveInTheseFields,

                (int)NMP.Commons.Enums.SwardManagement.CutForHayOnly => Resource.lblHowManyCutsWillYouHaveInTheseFields,

                (int)NMP.Commons.Enums.SwardManagement.GrazingAndSilage => Resource.lblHowManyCutsAndGrazingsWillYouHaveInTheseFields,

                _ => Resource.lblHowManyCutsAndGrazingsWillYouHaveInTheseFields
            };

            string message = string.Format(resourceText, fieldText);

            ModelState.AddModelError("PotentialCut", $"{message} {Resource.lblNotSet}");
        }
    }
    private void ValidateGrassYield(PlanViewModel model)
    {
        int i = 0;
        if (model.Crops != null)
        {
            foreach (var crop in model.Crops)
            {
                if (crop.Yield == null)
                {
                    if (model.GrassClassQuestion == (int)NMP.Commons.Enums.YieldQuestion.EnterASingleFigureForAllTheseFields)
                    {
                        ModelState.AddModelError(string.Concat(_cropPrefix, i, _yieldPrefix), string.Format(Resource.lblWhatIsTheTotalTargetDryMatterYieldForFields, crop.Year));

                        break;
                    }
                    else if (model.GrassClassQuestion == (int)NMP.Commons.Enums.YieldQuestion.EnterDifferentFiguresForEachField)
                    {
                        ModelState.AddModelError(string.Concat(_cropPrefix, i, _yieldPrefix), string.Format(Resource.lblWhatIsTheTotalTargetDryMatterYieldForField, crop.FieldName, crop.Year));

                    }
                }
                i++;
            }
        }
    }
    private void ValidateSwardTypeDefoliationOrSeason(PlanViewModel model)
    {
        if (model.SwardTypeId == null)
        {
            ModelState.AddModelError("SwardTypeId", string.Format(_twoParamStringFormat, string.Format(Resource.lblWhatIsTheSwardTypeForTheseFields, (model.FieldList.Count == 1 ? model.Crops[0].FieldName : Resource.lblTheseFields), model.Crops[0].Year), Resource.lblNotSet));
        }
        if (model.GrassSeason == null && model.CurrentSward == (int)NMP.Commons.Enums.CurrentSward.NewSward)
        {
            ModelState.AddModelError(_grassSeasonModelProp, string.Format(_twoParamStringFormat, string.Format(Resource.lblWhenIsTheSwardInTheseFields, (model.FieldList.Count == 1 ? model.Crops[0].FieldName : Resource.lblTheseFields), model.Year), Resource.lblNotSet));
        }
        if (model.DefoliationSequenceId == null && (model.SwardManagementId == (int)NMP.Commons.Enums.SwardManagement.GrazingAndSilage || model.SwardManagementId == (int)NMP.Commons.Enums.SwardManagement.GrazingAndHay))
        {
            ModelState.AddModelError("DefoliationSequenceId", string.Format(_twoParamStringFormat, string.Format(Resource.lblHowManyCutsAndGrazingsWillYouHaveInTheseFields, (model.FieldList.Count == 1 ? model.Crops[0].FieldName : Resource.lblTheseFields)), Resource.lblNotSet));
        }
    }
    private async Task<(PlanViewModel, Error?)> BindGrassProperties(PlanViewModel model)
    {
        Error? error = null;
        if (model.CropGroupId == (int)NMP.Commons.Enums.CropGroup.Grass)
        {
            model.CropGroup = Resource.lblGrass;
            model.IsCropTypeChange = false;
            model.IsCropGroupChange = false;

            (model, error) = await BindSwardType(model);
            (model, error) = await BindSwardManagement(model);
            (model, error) = await BindDefoliationSequence(model);

            List<GrassSeasonResponse> grassSeasons = await _cropLogic.FetchGrassSeasons();
            grassSeasons.RemoveAll(g => g.SeasonId == 0);
            model.GrassSeasonName = grassSeasons.Where(x => x.SeasonId == model.GrassSeason).Select(x => x.SeasonName).SingleOrDefault();
        }
        return (model, error);
    }

    private async Task<(PlanViewModel, Error?)> BindSwardType(PlanViewModel model)
    {
        Error? error = null;
        (List<SwardTypeResponse> swardTypeResponses, error) = await _cropLogic.FetchSwardTypesByCountry(model.FarmRB209CountryID.Value);
        if (error != null && !string.IsNullOrWhiteSpace(error.Message))
        {
            return (model, error);
        }
        else
        {
            if (swardTypeResponses.FirstOrDefault(x => x.SwardTypeId == model.SwardTypeId) != null)
            {
                ViewBag.SwardType = swardTypeResponses.FirstOrDefault(x => x.SwardTypeId == model.SwardTypeId)?.SwardType;
            }
            else
            {
                model.SwardTypeId = null;
            }
        }
        return (model, error);
    }
    private async Task<(PlanViewModel, Error?)> BindSwardManagement(PlanViewModel model)
    {
        Error? error = null;
        if (model.SwardManagementId != null)
        {
            (SwardManagementResponse swardManagementResponse, error) = await _cropLogic.FetchSwardManagementBySwardManagementId(model.SwardManagementId ?? 0);
            if (error != null)
            {
                return (model, error);
            }
            else
            {
                if (swardManagementResponse != null)
                {
                    ViewBag.SwardManagementName = swardManagementResponse.SwardManagement;

                }
                else
                {
                    model.SwardManagementId = null;
                }
            }
        }
        else
        {
            model.SwardManagementId = null;
        }

        return (model, error);
    }
    private async Task<(PlanViewModel, Error?)> BindDefoliationSequence(PlanViewModel model)
    {
        Error? error = null;
        if (model.DefoliationSequenceId != null)
        {
            (DefoliationSequenceResponse defoliationSequenceResponse, error) = await _cropLogic.FetchDefoliationSequencesById(model.DefoliationSequenceId ?? 0);
            if (error != null && !string.IsNullOrWhiteSpace(error.Message))
            {
                return (model, error);
            }
            else
            {
                if (defoliationSequenceResponse != null)
                {
                    var defoliations = defoliationSequenceResponse.DefoliationSequenceDescription;
                    string[] arrDefoliations = defoliations.Split(',').Select(s => CultureInfo.CurrentCulture.TextInfo.ToTitleCase(s.Trim()))
                                                   .ToArray();
                    ViewBag.DefoliationSequenceName = arrDefoliations;
                }
                else
                {
                    model.DefoliationSequenceId = null;
                }
            }
        }
        else
        {
            model.DefoliationSequenceId = null;
        }

        return (model, error);
    }
    [HttpGet]
    public async Task<IActionResult> CurrentSward(Guid? sessionId)
    {
        _logger.LogTrace("Crop Controller : CurrentSward() action called");
        PlanViewModel? model = _cropLogic.GetCropFromSession(sessionId);
        try
        {
            if (model == null)
            {
                return RedirectToDashboard();
            }
            BindNMPTFarmIdAndNameForNavigation(model);
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Crop Controller : Exception in CurrentSward() action : {Message} : {StackTrace}", ex.Message, ex.StackTrace);
            TempData["CurrentSwardError"] = ex.Message;
            return RedirectToAction(_cropGroupName, new { sessionId = sessionId });
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CurrentSward(PlanViewModel model)
    {
        _logger.LogTrace("Crop Controller : CropInfoTwo() post action called");
        try
        {

            if (model.CurrentSward == null)
            {
                ModelState.AddModelError(_currentSwardActionName, Resource.MsgSelectAnOptionBeforeContinuing);
            }
            BindNMPTFarmIdAndNameForNavigation(model);

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (model.IsCheckAnswer)
            {
                PlanViewModel planViewModel = _cropLogic.GetCropFromSession(model.SessionId) ?? new PlanViewModel();

                if (planViewModel.CurrentSward == model.CurrentSward && !model.IsAnyChangeInField && !model.IsPermanentSwardChange)
                {
                    return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
                }
                if (planViewModel.CurrentSward != null && planViewModel.CurrentSward != model.CurrentSward)
                {
                    model.IsCurrentSwardChange = true;
                }
            }

            if (model.IsCurrentSwardChange && (!model.IsCropTypeChange && !model.IsCropGroupChange))
            {
                model = await BindDefoliationSequenceForCurrentSward(model);
            }

            _cropLogic.SetCropToSession(model);

            return RedirectForCurrentSward(model);
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Crop Controller : Exception in CurrentSward() post action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["CurrentSwardError"] = ex.Message;
            return RedirectToAction(_currentSwardActionName, new { sessionId = model.SessionId });
        }
    }

    private IActionResult RedirectForCurrentSward(PlanViewModel model)
    {
        if (model.CurrentSward == (int)NMP.Commons.Enums.CurrentSward.NewSward)
        {
            return RedirectToAction(_grassSeasonModelProp, new { sessionId = model.SessionId });
        }
        else
        {
            model.GrassSeason = null;
            model.SowingDateQuestion = null;
            model.SowingDate = null;
            _cropLogic.SetCropToSession(model);
            if (model.IsCheckAnswer && (!model.IsFieldToBeRemoved.HasValue))
            {
                if (model.SwardTypeId == null || model.Crops.Any(x => x.Yield == null))
                {
                    return RedirectToAction(_swardType, new { sessionId = model.SessionId });
                }
                return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
            }
            else
            {
                return RedirectToAction(_swardType, new { sessionId = model.SessionId });
            }
        }
    }

    private async Task<PlanViewModel> BindDefoliationSequenceForCurrentSward(PlanViewModel model)
    {
        List<DefoliationSequenceResponse> defoliationSequenceResponses = new List<DefoliationSequenceResponse>();
        if (model.IsPermanentSward == false)
        {
            bool isNewSward = model.CurrentSward == (int)NMP.Commons.Enums.CurrentSward.NewSward;

            (defoliationSequenceResponses, _) = await _cropLogic.FetchDefoliationSequencesBySwardManagementIdAndNumberOfCut(model.SwardTypeId.Value, model.SwardManagementId ?? 0, isNewSward ? model.PotentialCut.Value + 1 : model.PotentialCut ?? 0, isNewSward, model.FarmRB209CountryID.Value);
        }
        else
        {
            (defoliationSequenceResponses, _) = await _cropLogic.FetchDefoliationSequencesBySwardManagementIdAndNumberOfCut(model.SwardTypeId.Value, model.SwardManagementId ?? 0, model.PotentialCut ?? 0, false, model.FarmRB209CountryID.Value);
        }


        if (defoliationSequenceResponses != null && defoliationSequenceResponses.Count > 0)
        {
            model.DefoliationSequenceId = defoliationSequenceResponses[0].DefoliationSequenceId;
            ViewBag.DefoliationSequenceResponses = defoliationSequenceResponses;
            bool isGrazedOnlyOrCutSilage = (model.SwardManagementId == (int)NMP.Commons.Enums.SwardManagement.GrazedOnly || model.SwardManagementId == (int)NMP.Commons.Enums.SwardManagement.CutForSilageOnly);
            if (isGrazedOnlyOrCutSilage && model.SwardTypeId == (int)NMP.Commons.Enums.SwardType.Grass && model.IsCheckAnswer)
            {
                model.GrassClassCounter = 0;
            }
            else if (model.SwardManagementId == (int)NMP.Commons.Enums.SwardManagement.CutForHayOnly && model.SwardTypeId == (int)NMP.Commons.Enums.SwardType.Grass && model.IsCheckAnswer)
            {
                model.GrassClassCounter = 0;

            }
            else
            {
                model.DefoliationSequenceId = null;
            }
        }

        model.Yield = null;
        model.Crops.ForEach(x => x.Yield = null);
        model.GrassSeason = null;
        _cropLogic.SetCropToSession(model);
        return model;
    }

    [HttpGet]
    public async Task<IActionResult> GrassSeason(Guid? sessionId)
    {
        _logger.LogTrace("Crop Controller : GrassSeason() action called");
        PlanViewModel? model = _cropLogic.GetCropFromSession(sessionId);
        try
        {
            if (model == null)
            {
                _logger.LogTrace("Crop Controller : GrassSeason() action called - CropData session is null");
                return RedirectToDashboard();
            }
            BindNMPTFarmIdAndNameForNavigation(model);

            List<GrassSeasonResponse> grassSeasons = await _cropLogic.FetchGrassSeasons();
            grassSeasons.RemoveAll(g => g.SeasonId == 0);
            ViewBag.GrassSeason = grassSeasons.OrderByDescending(x => x.SeasonId);
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Crop Controller : Exception in GrassSeason() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["GrassSeasonError"] = ex.Message;
            return RedirectToAction(_currentSwardActionName, new { sessionId = sessionId });
        }
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GrassSeason(PlanViewModel model)
    {
        _logger.LogTrace("Crop Controller : GrassSeason() post action called");
        try
        {
            if (model.GrassSeason == null)
            {
                ModelState.AddModelError(_grassSeasonModelProp, Resource.MsgSelectAnOptionBeforeContinuing);
            }
            BindNMPTFarmIdAndNameForNavigation(model);
            if (!ModelState.IsValid)
            {
                List<GrassSeasonResponse> grassSeasons = await _cropLogic.FetchGrassSeasons();
                grassSeasons.RemoveAll(g => g.SeasonId == 0);
                ViewBag.GrassSeason = grassSeasons.OrderByDescending(x => x.SeasonId);
                return View(model);
            }

            PlanViewModel planViewModel = _cropLogic.GetCropFromSession(model.SessionId) ?? new PlanViewModel();

            if (model.IsCheckAnswer && planViewModel.GrassSeason == model.GrassSeason && !model.IsAnyChangeInField)
            {
                return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
            }
            else if (planViewModel.GrassSeason != model.GrassSeason)
            {
                model.SowingDateQuestion = null;
                model.SowingDate = null;
            }
            _cropLogic.SetCropToSession(model);
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Crop Controller : Exception in GrassSeason() post action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["GrassSeasonError"] = ex.Message;
            return RedirectToAction(_grassSeasonModelProp, new { sessionId = model.SessionId });
        }

        return RedirectToAction(_sowingDateQuestion, new { sessionId = model.SessionId });
    }
    [HttpGet]
    public async Task<IActionResult> SwardType(Guid? sessionId)
    {
        _logger.LogTrace("Crop Controller : SwardType() action called");
        PlanViewModel? model = _cropLogic.GetCropFromSession(sessionId);
        try
        {
            if (model == null)
            {
                _logger.LogTrace("Crop Controller : SwardType() action called - CropData session is null");
                return RedirectToDashboard();
            }

            BindNMPTFarmIdAndNameForNavigation(model);
            (List<SwardTypeResponse> swardTypeResponses, Error error) = await _cropLogic.FetchSwardTypesByCountry(model.FarmRB209CountryID.Value);
            if (error != null && !string.IsNullOrWhiteSpace(error.Message))
            {
                TempData[_sowingDateError] = error.Message;
                return RedirectToAction(_sowingDate, new { sessionId = sessionId });
            }
            else
            {
                ViewBag.SwardType = swardTypeResponses;
            }
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Crop Controller : Exception in SwardType() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData[_sowingDateError] = ex.Message;
            return RedirectToAction(_sowingDate, new { sessionId = sessionId });
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SwardType(PlanViewModel model)
    {
        _logger.LogTrace("Crop Controller : SwardType() post action called");
        if (model.SwardTypeId == null)
        {
            ModelState.AddModelError("SwardTypeId", Resource.MsgSelectAnOptionBeforeContinuing);
        }
        BindNMPTFarmIdAndNameForNavigation(model);
        if (!ModelState.IsValid)
        {
            (List<SwardTypeResponse> swardTypeResponses, _) = await _cropLogic.FetchSwardTypesByCountry(model.FarmRB209CountryID.Value);
            ViewBag.SwardType = swardTypeResponses;
            return View(model);
        }

        PlanViewModel planViewModel = _cropLogic.GetCropFromSession(model.SessionId) ?? new PlanViewModel();

        if (model.IsCheckAnswer && planViewModel.SwardTypeId == model.SwardTypeId && !model.IsAnyChangeInField && !model.IsCurrentSwardChange && !model.IsPermanentSwardChange)
        {
            return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
        }
        else if (planViewModel.SwardTypeId != model.SwardTypeId)
        {
            model.SwardManagementId = null;
            model.PotentialCut = null;
            model.DefoliationSequenceId = null;
            model.GrassClassQuestion = null;
            model.Yield = null;
            model.Crops.ForEach(x => x.Yield = null);
            model.Crops.ForEach(x => x.PreviousGrass = null);
            model.FreshWeightYieldsPerField = null;
        }

        _cropLogic.SetCropToSession(model);
        return RedirectToAction("GrassManagement", new { sessionId = model.SessionId });
    }

    [HttpGet]
    public async Task<IActionResult> GrassManagement(Guid? sessionId)
    {
        _logger.LogTrace("Crop Controller : GrassManagement() action called");
        PlanViewModel? model = _cropLogic.GetCropFromSession(sessionId);
        try
        {
            if (model == null)
            {
                _logger.LogTrace("Crop Controller : GrassManagement() action called - CropData session is null");
                return RedirectToDashboard();
            }
            BindNMPTFarmIdAndNameForNavigation(model);

            (List<SwardManagementResponse> swardManagementResponses, Error error) = await _cropLogic.FetchSwardManagementBySwardTypeId(model.SwardTypeId ?? 0);
            if (error != null)
            {
                TempData["SwardManagementError"] = error.Message;
                return RedirectToAction(_swardType, new { sessionId = sessionId });
            }
            else
            {
                ViewBag.SwardManagement = swardManagementResponses;
            }
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Crop Controller : Exception in GrassManagement() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["SwardManagementError"] = ex.Message;
            return RedirectToAction(_swardType, new { sessionId = sessionId });
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GrassManagement(PlanViewModel model)
    {
        _logger.LogTrace("Crop Controller : GrassManagement() post action called");
        try
        {
            if (model.SwardManagementId == null)
            {
                ModelState.AddModelError("SwardManagementId", Resource.MsgSelectAnOptionBeforeContinuing);
            }
            BindNMPTFarmIdAndNameForNavigation(model);
            if (!ModelState.IsValid)
            {
                (List<SwardManagementResponse> swardManagementResponses, _) = await _cropLogic.FetchSwardManagements();
                ViewBag.SwardManagement = swardManagementResponses;
                return View(model);
            }
            PlanViewModel planViewModel = _cropLogic.GetCropFromSession(model.SessionId) ?? new PlanViewModel();

            if (model.IsCheckAnswer && planViewModel.SwardManagementId == model.SwardManagementId && !model.IsAnyChangeInField && !model.IsCurrentSwardChange && !model.IsPermanentSwardChange)
            {
                return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
            }
            else if (model.IsAnyChangeInField)
            {
                model.PotentialCut = null;
                model.DefoliationSequenceId = null;
                model.GrassClassQuestion = null;
                model.Yield = null;
                model.Crops.ForEach(x => x.Yield = null);
                model.Crops.ForEach(x => x.PreviousGrass = null);
                model.FreshWeightYieldsPerField = null;
            }
            if (model.IsCheckAnswer && planViewModel.SwardManagementId != model.SwardManagementId)
            {
                model.IsSwardManagementChange = true;
            }
            _cropLogic.SetCropToSession(model);
            return RedirectToAction(_defoliationActionName, new { sessionId = model.SessionId });
        }
        catch (Exception ex)
        {
            TempData["GrassManagementError"] = ex.Message;
            return View(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Defoliation(Guid? sessionId)
    {
        _logger.LogTrace("Crop Controller : Defoliation() action called");
        PlanViewModel? model = _cropLogic.GetCropFromSession(sessionId);
        try
        {
            if (model == null)
            {
                _logger.LogTrace("Crop Controller : Defoliation() action called - CropData session is null");
                return RedirectToDashboard();
            }
            BindNMPTFarmIdAndNameForNavigation(model);

            (List<PotentialCutResponse> potentialCuts, Error error) = await _cropLogic.FetchPotentialCutsBySwardTypeIdAndSwardManagementId(model.SwardTypeId ?? 0, model.SwardManagementId ?? 0);
            if (error != null && !string.IsNullOrWhiteSpace(error.Message))
            {
                TempData["SwardManagementError"] = error.Message;
                return RedirectToAction(_swardType, new { sessionId = sessionId });
            }
            else
            {
                ViewBag.PotentialCuts = potentialCuts;
            }
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Crop Controller : Exception in Defoliation() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData[_defoliationError] = ex.Message;
            return RedirectToAction("GrassManagement", new { sessionId = sessionId });
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Defoliation(PlanViewModel model)
    {
        _logger.LogTrace("Crop Controller : Defoliation() post action called");
        try
        {
            if (model.PotentialCut == null)
            {
                ModelState.AddModelError("PotentialCut", Resource.MsgSelectAnOptionBeforeContinuing);
            }
            BindNMPTFarmIdAndNameForNavigation(model);

            if (!ModelState.IsValid)
            {
                (List<PotentialCutResponse> potentialCuts, _) = await _cropLogic.FetchPotentialCutsBySwardTypeIdAndSwardManagementId(model.SwardTypeId ?? 0, model.SwardManagementId ?? 0);
                ViewBag.PotentialCuts = potentialCuts;
                return View(model);
            }

            PlanViewModel planViewModel = _cropLogic.GetCropFromSession(model.SessionId) ?? new PlanViewModel();

            if (model.IsCheckAnswer && planViewModel.PotentialCut == model.PotentialCut && !model.IsAnyChangeInField && !model.IsCurrentSwardChange && !model.IsPermanentSwardChange&&!model.IsSwardManagementChange)
            {
                return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
            }
            else if (model.IsAnyChangeInField)
            {
                model.DefoliationSequenceId = null;
                model.GrassClassQuestion = null;
                model.Yield = null;
                model.Crops.ForEach(x => x.Yield = null);
                model.Crops.ForEach(x => x.PreviousGrass = null);
                model.FreshWeightYieldsPerField = null;
            }
            if (model.IsCheckAnswer && planViewModel.PotentialCut != model.PotentialCut)
            {
                model.IsPotentialCutChange = true;
            }
            else if (model.IsCheckAnswer && planViewModel.PotentialCut != model.PotentialCut
                && model.FarmRB209CountryID == (int)NMP.Commons.Enums.RB209Country.Scotland
                && model.SwardTypeId != (int)NMP.Commons.Enums.SwardType.GrassWithLowClover)
            {
                // Number of cuts/grazings changed and this journey reaches FreshWeightYieldsDefault (Scotland, not low
                // clover), so the yield rows no longer match. Without this flag an unchanged "No" answer skips the Manual page.
                model.IsFreshWeightYieldsDefaultChange = true;
            }

            _cropLogic.SetCropToSession(model);
            return RedirectToAction(_defoliationSequenceActionName, new { sessionId = model.SessionId });
        }
        catch (Exception ex)
        {
            TempData[_defoliationError] = ex.Message;
            return View(model);
        }
    }




    private IActionResult RedirectGrazedOnlyOrCutForHayOrCurForSilage(PlanViewModel model, List<DefoliationSequenceResponse> defoliationSequenceResponses)
    {
        model.DefoliationSequenceId = defoliationSequenceResponses[0].DefoliationSequenceId;
        _cropLogic.SetCropToSession(model);
        if (model.SwardTypeId == (int)NMP.Commons.Enums.SwardType.Grass)
        {
            if (model.IsCheckAnswer)
            {
                model.GrassClassCounter = 0;
                _cropLogic.SetCropToSession(model);
            }
            return RedirectToAction(_grassGrowthClassActionName, new { sessionId = model.SessionId });
        }
        else
        {
            if (model.FarmRB209CountryID == (int)NMP.Commons.Enums.RB209Country.Scotland)
            {
                if (model.SwardTypeId == (int)NMP.Commons.Enums.SwardType.GrassWithLowClover)
                {
                    return RedirectToAction(_grassGrowthClassActionName, new { sessionId = model.SessionId });
                }
                else
                {
                    // Low clover leaves GrassClassCounter at Crops.Count; reset it or the site-class lookup in the yields pages overflows.
                    model.GrassClassCounter = 0;
                    model.FreshWeightDefaultCounter = 0;
                    model.FreshWeightManualCounter = 0;
                    model.FreshWeightDefaultEncryptedCounter = _fieldDataProtector.Protect(model.FreshWeightDefaultCounter.ToString());
                    model.FreshWeightManualEncryptedCounter = _fieldDataProtector.Protect(model.FreshWeightManualCounter.ToString());
                    _cropLogic.SetCropToSession(model);
                    return RedirectToAction(_freshWeightYieldsDefault, new { sessionId = model.SessionId });
                }
            }
            return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
        }
    }

    [HttpGet]
    public async Task<IActionResult> DefoliationSequence(Guid? sessionId)
    {
        _logger.LogTrace("Crop Controller : DefoliationSequence() action called");
        PlanViewModel? model = _cropLogic.GetCropFromSession(sessionId);
        try
        {
            if (model == null)
            {
                _logger.LogTrace("Crop Controller : DefoliationSequence() action called - CropData session is null");
                return RedirectToDashboard();
            }
            BindNMPTFarmIdAndNameForNavigation(model);

            List<DefoliationSequenceResponse> defoliationSequenceResponses = new List<DefoliationSequenceResponse>();
            (defoliationSequenceResponses, Error error) = await _cropLogic.FetchDefoliationSequencesBySwardManagementIdAndNumberOfCut(model.SwardTypeId.Value, model.SwardManagementId ?? 0, model.CurrentSward == (int)NMP.Commons.Enums.CurrentSward.NewSward ? model.PotentialCut.Value + 1 : model.PotentialCut ?? 0, model.CurrentSward == (int)NMP.Commons.Enums.CurrentSward.NewSward, model.FarmRB209CountryID.Value);
            if (error != null && !string.IsNullOrWhiteSpace(error.Message))
            {
                TempData[_defoliationError] = error.Message;
                return RedirectToAction(_defoliationActionName, new { sessionId = sessionId });
            }
            else
            {
                ViewBag.DefoliationSequenceResponses = defoliationSequenceResponses;
            }

            bool isGrazedOnlyOrCutForHayOrCurForSilage = model.SwardManagementId == (int)NMP.Commons.Enums.SwardManagement.GrazedOnly ||
                model.SwardManagementId == (int)NMP.Commons.Enums.SwardManagement.CutForHayOnly || model.SwardManagementId == (int)NMP.Commons.Enums.SwardManagement.CutForSilageOnly;
            //temporary code until api returns correct defoliation sequence for these
            if (isGrazedOnlyOrCutForHayOrCurForSilage)
            {
                return RedirectGrazedOnlyOrCutForHayOrCurForSilage(model, defoliationSequenceResponses);
            }
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Crop Controller : Exception in DefoliationSequence() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData[_defoliationError] = ex.Message;
            return RedirectToAction(_defoliationActionName, new { sessionId = sessionId });
        }

        return View(model);
    }
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DefoliationSequence(PlanViewModel model)
    {
        _logger.LogTrace("Crop Controller : DefoliationSequence() post action called");
        model.GrassClassCounter = 0;
        try
        {
            if (model.DefoliationSequenceId == null)
            {
                ModelState.AddModelError("DefoliationSequenceId", Resource.MsgSelectAnOptionBeforeContinuing);
            }
            BindNMPTFarmIdAndNameForNavigation(model);
            if (!ModelState.IsValid)
            {
                return await HandleInvalidDefoliationSequenceModel(model);
            }

            PlanViewModel planViewModel = _cropLogic.GetCropFromSession(model.SessionId) ?? new PlanViewModel();

            if (model.IsCheckAnswer && planViewModel.DefoliationSequenceId == model.DefoliationSequenceId && !model.IsAnyChangeInField && !model.IsCurrentSwardChange && !model.IsPermanentSwardChange&&!model.IsSwardManagementChange&&!model.IsPotentialCutChange)
            {
                return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
            }
            else if (model.IsAnyChangeInField)
            {
                model.GrassClassQuestion = null;
                model.Yield = null;
                model.Crops.ForEach(x => x.Yield = null);
                model.Crops.ForEach(x => x.PreviousGrass = null);
                model.FreshWeightYieldsPerField = null;
            }
            _cropLogic.SetCropToSession(model);

            return GetDefoliationSequenceRedirectResult(model);
        }
        catch (Exception ex)
        {
            TempData[_grassGrowthClassError] = ex.Message;
            return View(model);
        }
    }

    private async Task<IActionResult> HandleInvalidDefoliationSequenceModel(PlanViewModel model)
    {
        (List<DefoliationSequenceResponse> defoliationSequenceResponses, _) = await _cropLogic.FetchDefoliationSequencesBySwardManagementIdAndNumberOfCut(
            model.SwardTypeId.Value,
            model.SwardManagementId ?? 0,
            model.CurrentSward == (int)NMP.Commons.Enums.CurrentSward.NewSward ? model.PotentialCut.Value + 1 : model.PotentialCut ?? 0,
            model.CurrentSward == (int)NMP.Commons.Enums.CurrentSward.NewSward,
            model.FarmRB209CountryID.Value);

        ViewBag.DefoliationSequenceResponses = defoliationSequenceResponses;
        return View(model);
    }

    private IActionResult GetDefoliationSequenceRedirectResult(PlanViewModel model)
    {
        if (model.FarmRB209CountryID != (int)NMP.Commons.Enums.RB209Country.Scotland
            && (model.SwardManagementId == (int)NMP.Commons.Enums.SwardManagement.GrazingAndSilage
                || model.SwardManagementId == (int)NMP.Commons.Enums.SwardManagement.GrazingAndHay))
        {
            return model.SwardTypeId == (int)NMP.Commons.Enums.SwardType.Grass
                ? RedirectToAction(_grassGrowthClassActionName, new { sessionId = model.SessionId })
                : RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
        }

        if (model.FarmRB209CountryID == (int)NMP.Commons.Enums.RB209Country.Scotland)
        {
            if (model.SwardTypeId == (int)NMP.Commons.Enums.SwardType.GrassWithLowClover)
            {
                return RedirectToAction(_grassGrowthClassActionName, new { sessionId = model.SessionId });
            }
            else
            {
                model.FreshWeightDefaultCounter = 0;
                model.FreshWeightManualCounter = 0;
                model.FreshWeightDefaultEncryptedCounter = _fieldDataProtector.Protect(model.FreshWeightDefaultCounter.ToString());
                model.FreshWeightManualEncryptedCounter = _fieldDataProtector.Protect(model.FreshWeightManualCounter.ToString());
                _cropLogic.SetCropToSession(model);
                return RedirectToAction(_freshWeightYieldsDefault, new { sessionId = model.SessionId });
            }

        }

        return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
    }


    private async Task<(bool flowControl, IActionResult? value)> BindGrassClassData(string? q, PlanViewModel model, List<GrassGrowthClassResponse>? grassGrowthClasses, List<GrassSiteClassResponse>? grassSiteClasses)
    {
        bool isScotland = model.FarmRB209CountryID == (int)NMP.Commons.Enums.RB209Country.Scotland;

        if (string.IsNullOrWhiteSpace(q) && model.Crops != null && model.Crops.Count > 0)
        {
            if (model.GrassClassCounter >= model.Crops.Count)
            {
                model.GrassClassCounter = model.Crops.Count - 1;
            }
            model.GrassClassEncryptedCounter = _fieldDataProtector.Protect(model.GrassClassCounter.ToString());

            model.FieldID = model.Crops[model.GrassClassCounter].FieldID.Value;
            model.FieldName = model.Crops[model.GrassClassCounter].FieldName;
            ViewBag.FieldName = model.Crops[model.GrassClassCounter].FieldName;

            await SetGrassClassViewBagAndYieldRange(model, grassGrowthClasses, grassSiteClasses, isScotland);

            _cropLogic.SetCropToSession(model);
        }
        else if (!string.IsNullOrWhiteSpace(q) && model.Crops != null && model.Crops.Count > 0)
        {
            int itemCount = Convert.ToInt32(_fieldDataProtector.Unprotect(q));
            int index = itemCount - 1;//index 
            if (itemCount == 0)
            {
                return (false, RedirectForGrassGrowthClassGet(model));
            }

            model.FieldID = model.Crops[index].FieldID.Value;
            model.FieldName = (await _fieldLogic.FetchFieldByFieldId(model.Crops[index].FieldID.Value)).Name;

            model.GrassClassCounter = index;
            model.GrassClassEncryptedCounter = _fieldDataProtector.Protect(model.GrassClassCounter.ToString());
            model.FieldID = model.Crops[model.GrassClassCounter].FieldID;
            ViewBag.FieldName = model.Crops[model.GrassClassCounter].FieldName;

            await SetGrassClassViewBagAndYieldRange(model, grassGrowthClasses, grassSiteClasses, isScotland);

            _cropLogic.SetCropToSession(model);

            if (model.GrassClassQuestion != null)
            {
                return (false, RedirectToAction(_defoliationSequenceActionName, new { sessionId = model.SessionId }));
            }
        }

        _cropLogic.SetCropToSession(model);

        return (true, null);
    }

    private async Task SetGrassClassViewBagAndYieldRange(PlanViewModel model, List<GrassGrowthClassResponse>? grassGrowthClasses, List<GrassSiteClassResponse>? grassSiteClasses, bool isScotland)
    {
        if (isScotland)
        {
            var grassSiteClass = grassSiteClasses![model.GrassClassCounter];
            ViewBag.GrassClass = grassSiteClass.SiteClass;
            await FetchYieldRanges(model, grassSiteClass.SiteClassId);
        }
        else
        {
            var grassGrowthClass = grassGrowthClasses![model.GrassClassCounter];
            ViewBag.GrassClass = grassGrowthClass.GrassGrowthClassName;
            await FetchYieldRanges(model, grassGrowthClass.GrassGrowthClassId);
        }
    }

    private IActionResult RedirectForGrassGrowthClassGet(PlanViewModel model)
    {
        model.GrassClassCounter = 0;
        model.GrassClassEncryptedCounter = string.Empty;
        _cropLogic.SetCropToSession(model);

        //back button logic start
        if (model.SwardManagementId == (int)NMP.Commons.Enums.SwardManagement.GrazingAndSilage || model.SwardManagementId == (int)NMP.Commons.Enums.SwardManagement.GrazingAndHay)
        {
            return RedirectToAction(_defoliationSequenceActionName, new { sessionId = model.SessionId });
        }
        else if (model.SwardManagementId == (int)NMP.Commons.Enums.SwardManagement.GrazedOnly || model.SwardManagementId == (int)NMP.Commons.Enums.SwardManagement.CutForHayOnly || model.SwardManagementId == (int)NMP.Commons.Enums.SwardManagement.CutForSilageOnly && (model.SwardTypeId == (int)NMP.Commons.Enums.SwardType.Grass))
        {

            return RedirectToAction(_defoliationActionName, new { sessionId = model.SessionId });

        }

        return RedirectToAction(_defoliationSequenceActionName, new { sessionId = model.SessionId });
    }

    [HttpGet]
    public async Task<IActionResult> GrassClass(string? q, Guid? sessionId)
    {
        _logger.LogTrace("Crop Controller : GrassClass() action called");

        PlanViewModel? model = _cropLogic.GetCropFromSession(sessionId);
        try
        {
            if (model == null)
            {
                _logger.LogTrace("Crop Controller : GrassClass() action called - CropData session is null");

                return RedirectToDashboard();
            }
            BindNMPTFarmIdAndNameForNavigation(model);

            List<int> fieldIds = model.Crops.Select(crop => crop.FieldID ?? 0).ToList();

            bool isScotland = model.FarmRB209CountryID == (int)NMP.Commons.Enums.RB209Country.Scotland;

            (bool fetchFlowControl, IActionResult? fetchValue, List<int> grassClassIds, List<GrassGrowthClassResponse>? grassGrowthClasses, List<GrassSiteClassResponse>? grassSiteClasses) =
                await FetchGrassClasses(fieldIds, isScotland);

            if (!fetchFlowControl && fetchValue != null)
            {
                return fetchValue;
            }

            model.GrassClassDistinctCount = grassClassIds.Distinct().Count();

            if (model.GrassClassDistinctCount > 1)
            {
                model.GrassClassDistinctCount = grassClassIds.Count;
            }

            _cropLogic.SetCropToSession(model);
            (bool flowControl, IActionResult? value) = await BindGrassClassData(q, model, grassGrowthClasses, grassSiteClasses);
            if (!flowControl && value != null)
            {
                return value;
            }
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Crop Controller : Exception in GrassClass() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData[_grassGrowthClassError] = ex.Message;
            return RedirectToAction(_defoliationSequenceActionName, new { sessionId = sessionId });
        }

        _cropLogic.SetCropToSession(model);
        return View(model);
    }
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GrassClass(PlanViewModel model)
    {
        _logger.LogTrace("Crop Controller : GrassClass() post action called");

        List<int> fieldIds = new List<int>();
        bool isScotland = model.FarmRB209CountryID == (int)NMP.Commons.Enums.RB209Country.Scotland;

        PlanViewModel planViewModelBeforeUpdate = _cropLogic.GetCropFromSession(model.SessionId) ?? new PlanViewModel();
        ValidateGrassGrowthClassProperties(model);
        BindNMPTFarmIdAndNameForNavigation(model);
        if (!ModelState.IsValid)
        {
            model = await BindViewBegForGrassGrowthClass(model, fieldIds, isScotland);
            return View(model);
        }

        if (ShouldSkipToCheckAnswer(model, planViewModelBeforeUpdate))
        {
            model.GrassClassCounter = 1;
            model.GrassClassEncryptedCounter = _fieldDataProtector.Protect(model.GrassClassCounter.ToString());
            _cropLogic.SetCropToSession(model);
            IActionResult? redirectResult = await HandlePreviousGrassManagementRedirect(model);
            return redirectResult ?? RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
        }

        if (model.Crops.Count > 1 && model.GrassClassDistinctCount == 1)
        {
            if(model.GrassClassQuestion!=planViewModelBeforeUpdate.GrassClassQuestion)
            {
                model.IsGrassClassChange = true;
            }
            _cropLogic.SetCropToSession(model);
            if (IsGrassClassUnchanged(model, planViewModelBeforeUpdate))
            {
                return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
            }

            if (model.IsAnyChangeInField)
            {
                ResetYield(model);
            }
        }

        fieldIds.AddRange(model.Crops.Select(crop => crop.FieldID ?? 0));

        (bool flowControl, IActionResult? value, List<int> classIds, List<GrassGrowthClassResponse>? grassGrowthClasses, List<GrassSiteClassResponse>? grassSiteClasses) = await FetchGrassClasses(fieldIds, isScotland);
        if (!flowControl && value != null)
        {
            return value;
        }

        model = await BindPropertiesForGrassGrowthClass(model, grassGrowthClasses, grassSiteClasses, classIds, isScotland);

        _cropLogic.SetCropToSession(model);
        return await RedirectForGrassGrowthClass(model);
    }

    private static bool ShouldSkipToCheckAnswer(PlanViewModel model, PlanViewModel planViewModelBeforeUpdate)
    {
        return model.Crops.Count == 1 ||
               (model.GrassClassDistinctCount > 1 && IsYieldUnchangedInCheckAnswer(model, planViewModelBeforeUpdate));
    }

    private static bool IsYieldUnchangedInCheckAnswer(PlanViewModel model, PlanViewModel planViewModelBeforeUpdate)
    {
        return model.IsCheckAnswer
            && planViewModelBeforeUpdate.Crops[model.GrassClassCounter].Yield == model.Crops[model.GrassClassCounter].Yield
            && !model.IsAnyChangeInField
            && !model.IsCurrentSwardChange;
    }

    private static bool IsGrassClassUnchanged(PlanViewModel model, PlanViewModel planViewModelBeforeUpdate)
    {
        return model.IsCheckAnswer
            && planViewModelBeforeUpdate.GrassClassQuestion == model.GrassClassQuestion
            && !model.IsPermanentSwardChange && !model.IsSwardManagementChange && !model.IsPotentialCutChange
            && !model.IsAnyChangeInField
            && !model.IsCurrentSwardChange;
    }

    private static void ResetYield(PlanViewModel model)
    {
        model.Yield = null;
        model.Crops.ForEach(x => x.Yield = null);
    }

    private async Task<IActionResult> RedirectForGrassGrowthClass(PlanViewModel model)
    {
        if (model.GrassClassDistinctCount == 1 && model.Crops.Count > 1)
        {
            return RedirectToAction(_dryMatterYieldActionName, new { sessionId = model.SessionId });
        }

        if (model.GrassClassCounter == model.Crops.Count)
        {
            IActionResult? redirectResult = await HandlePreviousGrassManagementRedirect(model);
            return redirectResult ?? RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
        }

        return RedirectForPendingGrassClass(model);
    }

    private IActionResult RedirectForPendingGrassClass(PlanViewModel model)
    {
        if (model.IsCheckAnswer && model.GrassClassQuestion == null && !model.IsAnyChangeInField && model.GrassClassCounter == model.Crops.Count)
        {
            return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
        }

        if (model.IsCheckAnswer && !model.IsAnyChangeInField && model.GrassClassCounter < model.Crops.Count)
        {
            if (model.Crops[model.GrassClassCounter].Yield == null)
            {
                return View(model);
            }

            return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
        }

        return View(model);
    }



    private async Task<PlanViewModel> BindPropertiesForGrassGrowthClass(
        PlanViewModel model,
        List<GrassGrowthClassResponse>? grassGrowthClasses,
        List<GrassSiteClassResponse>? grassSiteClasses,
        List<int> classIds,
        bool isScotland)
    {
        model.GrassClassDistinctCount = classIds.Distinct().Count();
        if (model.GrassClassDistinctCount > 1)
        {
            model.GrassClassDistinctCount = classIds.Count;
        }

        for (int i = 0; i < model.Crops.Count; i++)
        {
            if (model.FieldID == model.Crops[i].FieldID.Value)
            {
                model.GrassClassCounter++;
                if (i + 1 < model.Crops.Count)
                {
                    model.FieldID = model.Crops[i + 1].FieldID.Value;
                    model.FieldName = model.Crops[i + 1].FieldName;
                    ViewBag.FieldName = model.Crops[i + 1].FieldName;

                    if (isScotland)
                    {
                        ViewBag.GrassClass = grassSiteClasses![i + 1].SiteClass;
                        await FetchYieldRanges(model, grassSiteClasses[i + 1].SiteClassId);
                    }
                    else
                    {
                        ViewBag.GrassClass = grassGrowthClasses![i + 1].GrassGrowthClassName;
                        await FetchYieldRanges(model, grassGrowthClasses[i + 1].GrassGrowthClassId);
                    }
                }
                break;
            }
        }
        model.GrassClassEncryptedCounter = _fieldDataProtector.Protect(model.GrassClassCounter.ToString());

        PlanViewModel planViewModel = _cropLogic.GetCropFromSession(model.SessionId) ?? new PlanViewModel();
        if (model.GrassClassQuestion != planViewModel.GrassClassQuestion)
        {
            model.DryMatterYieldCounter = 0;
            model.DryMatterYieldEncryptedCounter = _cropDataProtector.Protect(model.DryMatterYieldCounter.ToString());
            model.Crops.ForEach(x => x.Yield = null);
        }
        return model;
    }

    // Scotland-aware fetch shared by GET and POST: Scotland uses Grass Site Class, England/Wales uses Grass Growth Class.
    private async Task<(bool flowControl, IActionResult? value, List<int> classIds, List<GrassGrowthClassResponse>? grassGrowthClasses, List<GrassSiteClassResponse>? grassSiteClasses)> FetchGrassClasses(List<int> fieldIds, bool isScotland)
    {
        Error? error;
        List<int> classIds = new List<int>();
        List<GrassGrowthClassResponse>? grassGrowthClasses = null;
        List<GrassSiteClassResponse>? grassSiteClasses = null;

        if (isScotland)
        {
            (grassSiteClasses, error) = await _cropLogic.FetchGrassSiteClass(fieldIds);
            if (grassSiteClasses != null && grassSiteClasses.Count > 0)
            {
                classIds = grassSiteClasses.Select(x => x.SiteClassId).ToList();
            }
        }
        else
        {
            (grassGrowthClasses, error) = await _cropLogic.FetchGrassGrowthClass(fieldIds);
            if (grassGrowthClasses != null && grassGrowthClasses.Count > 0)
            {
                classIds = grassGrowthClasses.Select(x => x.GrassGrowthClassId).ToList();
            }
        }

        if (error != null && !string.IsNullOrWhiteSpace(error.Message))
        {
            ViewBag.Error = error.Message;
            return (flowControl: false, value: Functions.RedirectToErrorHandler((int)HttpStatusCode.InternalServerError), classIds, grassGrowthClasses, grassSiteClasses);
        }

        return (flowControl: true, value: null, classIds, grassGrowthClasses, grassSiteClasses);
    }

    private async Task<PlanViewModel> BindViewBegForGrassGrowthClass(PlanViewModel model, List<int> fieldIds, bool isScotland)
    {
        foreach (var crop in model.Crops)
        {
            fieldIds.Add(crop.FieldID ?? 0);
        }

        model.FieldID = model.Crops[0].FieldID.Value;
        model.FieldName = model.Crops[model.GrassClassCounter].FieldName;
        ViewBag.FieldName = model.Crops[model.GrassClassCounter].FieldName;

        if (isScotland)
        {
            (List<GrassSiteClassResponse> grassSiteClasses, _) = await _cropLogic.FetchGrassSiteClass(fieldIds);
            if (grassSiteClasses != null)
            {
                ViewBag.GrassClass = grassSiteClasses[model.GrassClassCounter].SiteClass;
                await FetchYieldRanges(model, grassSiteClasses[model.GrassClassCounter].SiteClassId);
            }
        }
        else
        {
            (List<GrassGrowthClassResponse> grassGrowthClasses, _) = await _cropLogic.FetchGrassGrowthClass(fieldIds);
            if (grassGrowthClasses != null)
            {
                ViewBag.GrassClass = grassGrowthClasses[model.GrassClassCounter].GrassGrowthClassName;
                await FetchYieldRanges(model, grassGrowthClasses[model.GrassClassCounter].GrassGrowthClassId);
            }
        }
        return model;
    }

    private void ValidateGrassGrowthClassProperties(PlanViewModel model)
    {
        if ((model.Crops.Count == 1 || model.GrassClassDistinctCount > 1) && model.Crops[model.GrassClassCounter].Yield == null)
        {

            ModelState.AddModelError(_cropPrefix + model.GrassClassCounter + _yieldPrefix, Resource.MsgSelectAnOptionBeforeContinuing);
        }
        if (model.Crops.Count > 1 && model.GrassClassDistinctCount == 1 && model.GrassClassQuestion == null)
        {

            ModelState.AddModelError("GrassClassQuestion", Resource.MsgSelectAnOptionBeforeContinuing);
        }
    }

    private async Task FetchYieldRanges(PlanViewModel model, int grassGrowthClassesId)
    {
        (List<YieldRangesResponse> yieldRangesEnglandAndWalesResponses, _) = await _cropLogic.FetchYieldRangesBySequenceIdAndGrassGrowthClassIdAsync(model.DefoliationSequenceId ?? 0, grassGrowthClassesId, model.FarmRB209CountryID ?? 0);
        if (yieldRangesEnglandAndWalesResponses != null && yieldRangesEnglandAndWalesResponses.Count > 0)
        {
            ViewBag.YieldMin = yieldRangesEnglandAndWalesResponses[0];
            ViewBag.YieldMax = yieldRangesEnglandAndWalesResponses[yieldRangesEnglandAndWalesResponses.Count - 1];
            ViewBag.YieldRanges = yieldRangesEnglandAndWalesResponses.OrderByDescending(x => x.YieldId);
        }


    }


    [HttpGet]
    public async Task<IActionResult> DryMatterYield(string q, Guid? sessionId)
    {
        _logger.LogTrace("Crop Controller : DryMatterYield({Q}) action called", q);
        PlanViewModel? model = _cropLogic.GetCropFromSession(sessionId);

        try
        {
            if (model == null)
            {
                _logger.LogTrace("Crop Controller : DryMatterYield() action called - CropData session is null");
                return RedirectToDashboard();
            }
            BindNMPTFarmIdAndNameForNavigation(model);

            List<int> fieldIds = model.Crops.Select(crop => crop.FieldID ?? 0).ToList();
            bool isScotland = model.FarmRB209CountryID == (int)NMP.Commons.Enums.RB209Country.Scotland;

            (bool fetchFlowControl, IActionResult? fetchValue, _, List<GrassGrowthClassResponse>? grassGrowthClasses, List<GrassSiteClassResponse>? grassSiteClasses) =
                await FetchGrassClasses(fieldIds, isScotland);

            if (!fetchFlowControl && fetchValue != null)
            {
                return fetchValue;
            }

            if (model.Crops != null && model.Crops.Count > 0)
            {
                if (string.IsNullOrWhiteSpace(q))
                {
                    await InitialiseDryMatterYield(model, isScotland, grassGrowthClasses, grassSiteClasses);
                }
                else
                {
                    IActionResult? redirect =
                        await BindDryMatterYieldForCounter(model, q, isScotland, grassGrowthClasses, grassSiteClasses);

                    if (redirect != null)
                    {
                        return redirect;
                    }
                }
            }

            return View(model);
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Crop Controller : Exception in DryMatterYield() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["DryMatterYieldError"] = ex.Message;
            return RedirectToAction(_grassGrowthClassActionName, new { sessionId = sessionId });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DryMatterYield(PlanViewModel model)
    {
        _logger.LogTrace("Crop Controller : DryMatterYield() post action called");

        bool isScotland = model.FarmRB209CountryID == (int)NMP.Commons.Enums.RB209Country.Scotland;

        Error? error = null;
        List<int> fieldIds = await ValidateDryMatterYield(model, isScotland);
        BindNMPTFarmIdAndNameForNavigation(model);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        List<GrassGrowthClassResponse>? grassGrowthClasses = null;
        List<GrassSiteClassResponse>? grassSiteClasses = null;

        if (isScotland)
        {
            (grassSiteClasses, error) = await _cropLogic.FetchGrassSiteClass(fieldIds);
        }
        else
        {
            (grassGrowthClasses, error) = await _cropLogic.FetchGrassGrowthClass(fieldIds);
        }

        if (error != null && !string.IsNullOrWhiteSpace(error.Message))
        {
            TempData["DryMatterYieldError"] = error.Message;
            return View(model);
        }

        model.GrassClassCounter = 0;
        if (model.GrassClassQuestion == (int)NMP.Commons.Enums.YieldQuestion.EnterDifferentFiguresForEachField)
        {
            (bool flowControl, IActionResult? value) = await RedirectForDryMatterIfDifferentFigure(model, grassGrowthClasses, grassSiteClasses, isScotland);
            if (!flowControl && value != null)
            {
                return value;
            }
        }
        else if (model.GrassClassQuestion == (int)NMP.Commons.Enums.YieldQuestion.EnterASingleFigureForAllTheseFields)
        {
            return await RedirectForDryMatterIfSingleFigure(model);
        }

        if (model.DryMatterYieldCounter == model.Crops.Count ||
            (model.IsCheckAnswer && model.Crops.Where((crop, index) => index != model.DryMatterYieldCounter - 1).All(crop => crop != null && crop.Yield != null)))
        {
            _cropLogic.SetCropToSession(model);
            return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
        }
        return View(model);
    }

    private async Task InitialiseDryMatterYield(
        PlanViewModel model,
        bool isScotland,
        List<GrassGrowthClassResponse>? grassGrowthClasses,
        List<GrassSiteClassResponse>? grassSiteClasses)
    {
        model.DryMatterYieldEncryptedCounter = _fieldDataProtector.Protect(model.DryMatterYieldCounter.ToString());

        if (model.DryMatterYieldCounter == 0)
        {
            model.FieldID = model.Crops[0].FieldID.Value;
        }

        await BindYieldRange(model, GetClassId(isScotland, 0, grassGrowthClasses, grassSiteClasses));
        _cropLogic.SetCropToSession(model);
    }

    private async Task<IActionResult?> BindDryMatterYieldForCounter(
        PlanViewModel model,
        string q,
        bool isScotland,
        List<GrassGrowthClassResponse>? grassGrowthClasses,
        List<GrassSiteClassResponse>? grassSiteClasses)
    {
        int itemCount = Convert.ToInt32(_fieldDataProtector.Unprotect(q));
        int index = itemCount - 1; // index of list

        if (itemCount == 0)
        {
            model.DryMatterYieldCounter = 0;
            model.DryMatterYieldEncryptedCounter = string.Empty;
            _cropLogic.SetCropToSession(model);
            return RedirectToAction(_grassGrowthClassActionName, new { sessionId = model.SessionId });
        }

        model.FieldID = model.Crops[index].FieldID.Value;
        model.FieldName = (await _fieldLogic.FetchFieldByFieldId(model.Crops[index].FieldID.Value)).Name;
        model.DryMatterYieldCounter = index;
        model.DryMatterYieldEncryptedCounter = _fieldDataProtector.Protect(model.DryMatterYieldCounter.ToString());

        _cropLogic.SetCropToSession(model);

        await FetchYieldRanges(model, GetClassId(isScotland, index, grassGrowthClasses, grassSiteClasses));
        return null;
    }

    private static int GetClassId(bool isScotland, int index, List<GrassGrowthClassResponse>? grassGrowthClasses, List<GrassSiteClassResponse>? grassSiteClasses)
    {
        return isScotland
            ? grassSiteClasses![index].SiteClassId
            : grassGrowthClasses![index].GrassGrowthClassId;
    }


    private async Task<IActionResult> RedirectForDryMatterIfSingleFigure(PlanViewModel model)
    {
        model.DryMatterYieldCounter = 1;
        for (int i = 0; i < model.Crops.Count; i++)
        {
            model.Crops[i].Yield = model.Crops[0].Yield;
        }

        model.DryMatterYieldEncryptedCounter = _fieldDataProtector.Protect(model.DryMatterYieldCounter.ToString());
        _cropLogic.SetCropToSession(model);

        if (model.IsCheckAnswer && (!model.IsAnyChangeInField) && (!model.IsCropGroupChange) && (!model.IsCropTypeChange) && (!model.IsCurrentSwardChange) && (!model.IsPermanentSwardChange) && (!model.IsSwardManagementChange) && (!model.IsPotentialCutChange) && (!model.IsGrassClassChange))
        {
            _cropLogic.SetCropToSession(model);
            return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
        }
        IActionResult? redirectResult = await HandlePreviousGrassManagementRedirect(model);
        if (redirectResult != null)
        {
            return redirectResult;
        }

        return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
    }

    private async Task<(bool flowControl, IActionResult? value)> RedirectForDryMatterIfDifferentFigure(PlanViewModel model, List<GrassGrowthClassResponse>? grassGrowthClasses, List<GrassSiteClassResponse>? grassSiteClasses, bool isScotland)
    {
        await MoveToNextDryMatterField(model, grassGrowthClasses, grassSiteClasses, isScotland);

        model.DryMatterYieldEncryptedCounter = _fieldDataProtector.Protect(model.DryMatterYieldCounter.ToString());
        _cropLogic.SetCropToSession(model);
        if (model.IsCheckAnswer && (!model.IsAnyChangeInField) && (!model.IsCropGroupChange) && (!model.IsCropTypeChange) && (!model.IsCurrentSwardChange) && (!model.IsPermanentSwardChange) && (!model.IsSwardManagementChange) && (!model.IsPotentialCutChange)&&!model.IsGrassClassChange)
        {
            _cropLogic.SetCropToSession(model);
            return (flowControl: false, value: RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId }));
        }
        if (model.FarmRB209CountryID == (int)NMP.Commons.Enums.RB209Country.Scotland)
        {
            //call api for this
            (bool flowControl, IActionResult value) = await CheckPreviousGrassManagementRedirect(model);
            if (!flowControl)
            {
                return (flowControl: true, value: value);
            }
        }
        return (flowControl: true, value: null);
    }

    private async Task MoveToNextDryMatterField(PlanViewModel model, List<GrassGrowthClassResponse>? grassGrowthClasses, List<GrassSiteClassResponse>? grassSiteClasses, bool isScotland)
    {
        for (int i = 0; i < model.Crops.Count; i++)
        {
            if (model.FieldID == model.Crops[i].FieldID.Value)
            {
                model.DryMatterYieldCounter++;
                if (i + 1 < model.Crops.Count)
                {
                    model.FieldID = model.Crops[i + 1].FieldID.Value;

                    if (isScotland)
                    {
                        await BindYieldRange(model, grassSiteClasses![i + 1].SiteClassId);
                    }
                    else
                    {
                        await BindYieldRange(model, grassGrowthClasses![i + 1].GrassGrowthClassId);
                    }
                }

                break;
            }
        }
    }

    private async Task BindYieldRange(PlanViewModel model, int grassGrowthClassId)
    {
        (List<YieldRangesResponse> yieldRangesEnglandAndWalesResponses, _) = await _cropLogic.FetchYieldRangesBySequenceIdAndGrassGrowthClassIdAsync(model.DefoliationSequenceId ?? 0, grassGrowthClassId, model.FarmRB209CountryID ?? 0);

        if (yieldRangesEnglandAndWalesResponses != null)
        {
            ViewBag.YieldRanges = yieldRangesEnglandAndWalesResponses.OrderByDescending(x => x.YieldId);
        }

    }

    private async Task<List<int>> ValidateDryMatterYield(PlanViewModel model, bool isScotland)
    {
        List<int> fieldIds = new List<int>();
        if (model.Crops.Count > 1 && model.GrassClassDistinctCount == 1)
        {
            if (model.Crops[model.DryMatterYieldCounter].Yield == null)
            {
                ModelState.AddModelError(_cropPrefix + model.DryMatterYieldCounter + _yieldPrefix, Resource.MsgSelectAnOptionBeforeContinuing);
            }
            foreach (var crop in model.Crops)
            {
                fieldIds.Add(crop.FieldID ?? 0);
            }

            if (isScotland)
            {
                (List<GrassSiteClassResponse> grassSiteClasses, _) = await _cropLogic.FetchGrassSiteClass(fieldIds);
                await BindYieldRange(model, grassSiteClasses[model.GrassClassCounter].SiteClassId);
            }
            else
            {
                (List<GrassGrowthClassResponse> grassGrowthClasses, _) = await _cropLogic.FetchGrassGrowthClass(fieldIds);
                await BindYieldRange(model, grassGrowthClasses[model.GrassClassCounter].GrassGrowthClassId);
            }
        }
        return fieldIds;
    }

    [HttpGet]
    public IActionResult Cancel(Guid? sessionId)
    {
        _logger.LogTrace("Crop Controller : Cancel() action called");
        PlanViewModel? model = _cropLogic.GetCropFromSession(sessionId);
        try
        {
            if (model == null)
            {
                _logger.LogTrace("Crop Controller : Cancel() action called - CropData session is null");
                return RedirectToDashboard();
            }
            BindNMPTFarmIdAndNameForNavigation(model);
            return View(model);
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Crop Controller : Exception in Cancel() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData[_errorCreatePlan] = ex.Message;
            return RedirectToAction(_checkAnswerActionName, new { sessionId = sessionId });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(PlanViewModel model)
    {
        _logger.LogTrace("Crop Controller : Cancel() post action called");
        if (model.IsCancel == null)
        {
            ModelState.AddModelError("IsCancel", Resource.MsgSelectAnOptionBeforeContinuing);
        }
        BindNMPTFarmIdAndNameForNavigation(model);
        if (!ModelState.IsValid)
        {
            return View("Cancel", model);
        }
        if (!model.IsCancel.Value)
        {
            return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
        }
        else
        {
            _cropLogic.RemoveCropSession(model.SessionId);
            return await RedirectForCancel(model);
        }
    }
    private IActionResult RedirectForCancelNotComingFromRec(PlanViewModel model, List<HarvestYearPlanResponse> harvestYearPlanResponse)
    {
        if (harvestYearPlanResponse.Count > 0)
        {
            return RedirectToAction(_harvestYearOverviewActionName, new
            {
                id = model.EncryptedFarmId,
                year = model.EncryptedHarvestYear,
                sessionId = model.SessionId
            });
        }
        else
        {
            return RedirectToAction("FarmList", "Farm");
        }

    }

    private async Task<IActionResult> RedirectForCancel(PlanViewModel model)
    {
        model.EncryptedHarvestYear = _farmDataProtector.Protect(model.Year.ToString());
        (List<HarvestYearPlanResponse> harvestYearPlanResponse, Error error) = await _cropLogic.FetchHarvestYearPlansByFarmId(model.Year.Value, Convert.ToInt32(_farmDataProtector.Unprotect(model.EncryptedFarmId)));
        if (!string.IsNullOrWhiteSpace(error?.Message))
        {
            TempData["CancelPageError"] = error.Message;
            return View("Cancel", model);
        }
        if (!string.IsNullOrWhiteSpace(model.EncryptedIsCropUpdate) && (model.IsComingFromRecommendation == null))
        {
            return RedirectForCancelNotComingFromRec(model, harvestYearPlanResponse);
        }

        if ((!string.IsNullOrWhiteSpace(model.EncryptedIsCropUpdate)) && (model.IsComingFromRecommendation != null && model.IsComingFromRecommendation.Value))
        {
            return RedirectToAction(_recommendationsActionName, new
            {
                q = model.EncryptedFarmId,
                r = model.EncryptedFieldId,
                s = model.EncryptedHarvestYear,
                sessionId = model.SessionId
            });
        }

        return RedirectForCancelNotComingFromRec(model, harvestYearPlanResponse);
    }
    private async Task<PlanViewModel> BindCropInfo1AndCropInfo2(PlanViewModel model, HarvestYearPlanResponse harvestYearPlanResponse)
    {
        model.CropInfo1 = harvestYearPlanResponse.CropInfo1;
        model.CropInfo2 = harvestYearPlanResponse.CropInfo2;
        if (model.CropTypeID != null && model.CropInfo1 != null)
        {
            model.CropInfo1Name = await _cropLogic.FetchCropInfo1NameByCropTypeIdAndCropInfo1Id(model.CropTypeID.Value, model.CropInfo1.Value);
        }

        if (model.CropInfo2 != null)
        {
            model.CropInfo2Name = await _cropLogic.FetchCropInfo2NameByCropInfo2Id(model.CropInfo2.Value);
        }

        ViewBag.EncryptedCropTypeId = _cropDataProtector.Protect(model.CropType.ToString());
        if (!string.IsNullOrWhiteSpace(model.CropGroupName))
        {
            ViewBag.EncryptedCropGroupName = _cropDataProtector.Protect(model.CropGroupName);
        }
        return model;
    }
    [HttpGet]
    public async Task<IActionResult> CheckYourPlanData(string? year, string? q, Guid? sessionId)
    {
        _logger.LogTrace("Crop Controller : CheckYourPlanData() action called");
        PlanViewModel? model = null;
        if (sessionId.HasValue)
        {
            model = _cropLogic.GetCropFromSession(sessionId) ?? new PlanViewModel();
        }
        else
        {
            model = new PlanViewModel();
        }
        int farmId = 0;
        FarmResponse? farm = new FarmResponse();
        Error? error = null;
        try
        {
            if (!string.IsNullOrWhiteSpace(q))
            {
                farmId = Convert.ToInt32(_farmDataProtector.Unprotect(q));
                (farm, error) = await _farmLogic.FetchFarmByIdAsync(farmId);
                model.EncryptedFarmId = q;
                model.Year = Convert.ToInt32(_farmDataProtector.Unprotect(year));
            }

            model.FarmName = farm?.Name;

            (model, List<PlanSummaryResponse> planSummaryResponse) = await FetchPlanAndCropYourPlanData(year, model, farmId, true);
            _cropLogic.SetCropToSession(model);
            (int? topPrevCroppingYear, error) = await _previousCroppingLogic.FetchPreviousCroppingYearByFarmdId(farmId);


            BindNMPTFarmIdAndNameForNavigation(model);
            if (string.IsNullOrWhiteSpace(error?.Message) && topPrevCroppingYear > 0)
            {
                return await RedirectForCheckYourData(q, model, error, planSummaryResponse, topPrevCroppingYear);
            }
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Crop Controller : Exception in CheckYourPlanData() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["CheckYourPlanDataError"] = ex.Message;
            return RedirectToAction(_plansAndRecordsOverviewActionName, "Crop", new { id = q, sessionId = sessionId });
        }

        return View(model);
    }

    private async Task<IActionResult> RedirectForCheckYourData(string? q, PlanViewModel model, Error error, List<PlanSummaryResponse> planSummaryResponse, int? topPrevCroppingYear)
    {
        DateTime currentDate = DateTime.Now;
        DateTime harvestYearEndDate = new DateTime(currentDate.Year, 7, 31, 0, 0, 0, DateTimeKind.Local);
        int currentHarvestYear = currentDate > harvestYearEndDate ? currentDate.Year + 1 : currentDate.Year;
        List<int> yearList = new List<int>();
        if (planSummaryResponse != null && planSummaryResponse.Count > 0)
        {
            model = FetchHarvestYearList(model, planSummaryResponse, topPrevCroppingYear, currentHarvestYear, yearList, false);

            if (model.HarvestYear?.Count > 0)
            {
                model.HarvestYear = model.HarvestYear.OrderByDescending(x => x.Year).ToList();
            }

            _cropLogic.SetCropToSession(model);
            bool isPreviousYearPlanExist = false;

            isPreviousYearPlanExist = model.HarvestYear.Any(x => x.Year < model.Year && x.IsAnyPlan);

            if (isPreviousYearPlanExist)
            {
                //to remove base year from HarvestYear list
                model = await FilterHarvestYearList(model, error);
                _cropLogic.SetCropToSession(model);
                if (model.HarvestYear != null && model.HarvestYear.All(x => !x.IsAnyPlan))
                {
                    return RedirectToAction(_harvestYearForPlanActionName, new { q = q, year = _farmDataProtector.Protect(model.Year.ToString()), isPlanRecord = false, sessionId = model.SessionId });
                }

                return View(model);
            }
            else
            {
                return RedirectToAction(_harvestYearForPlanActionName, new { q = q, year = _farmDataProtector.Protect(model.Year.ToString()), isPlanRecord = true, sessionId = model.SessionId });
            }
        }
        else
        {
            return RedirectToAction(_harvestYearForPlanActionName, new { q = q, year = _farmDataProtector.Protect(model.Year.ToString()), isPlanRecord = true, sessionId = model.SessionId });
        }
    }

    private async Task<PlanViewModel> FilterHarvestYearList(PlanViewModel model, Error error)
    {
        foreach (var year in model.HarvestYear.Select(yr => yr.Year).ToList())
        {
            (List<HarvestYearPlanResponse> harvestYearPlanResponseForFilter, error) = await _cropLogic.FetchHarvestYearPlansByFarmId(year, Convert.ToInt32(_farmDataProtector.Unprotect(model.EncryptedFarmId)));

            if (harvestYearPlanResponseForFilter.Count > 0)
            {
                var baseYearCrops = harvestYearPlanResponseForFilter.All(x => x.IsBasePlan != null && x.IsBasePlan.Value);
                if (baseYearCrops)
                {
                    model.HarvestYear = model.HarvestYear.Where(x => x.Year != year).ToList();
                    _cropLogic.SetCropToSession(model);
                }
            }
        }
        return model;
    }

    [HttpGet]
    public async Task<IActionResult> CopyExistingPlan(string q, Guid? sessionId)
    {
        _logger.LogTrace("Crop Controller : CopyExistingPlan() action called");
        PlanViewModel model = _cropLogic.GetCropFromSession(sessionId) ?? new PlanViewModel();

        if (string.IsNullOrWhiteSpace(q))
        {
            _logger.LogTrace("Crop Controller : CopyExistingPlan() action called - Query string is null or empty");
            return await Task.FromResult(Functions.RedirectToErrorHandler((int)HttpStatusCode.BadRequest));
        }


        if (!string.IsNullOrEmpty(q))
        {
            model.FarmID = Convert.ToInt32(_farmDataProtector.Unprotect(q));
            model.EncryptedFarmId = q;
        }
        BindNMPTFarmIdAndNameForNavigation(model);

        _cropLogic.SetCropToSession(model);
        return await Task.FromResult(View(model));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CopyExistingPlan(PlanViewModel model)
    {
        _logger.LogTrace("Crop Controller : CopyExistingPlan() post action called");

        if (model.CopyExistingPlan == null)
        {
            ModelState.AddModelError("CopyExistingPlan", Resource.MsgSelectAnOptionBeforeContinuing);
        }

        BindNMPTFarmIdAndNameForNavigation(model);
        if (!ModelState.IsValid)
        {
            return await Task.FromResult(View(model));
        }

        _cropLogic.SetCropToSession(model);

        if (model.IsCheckAnswer)
        {
            return await Task.FromResult(RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId }));
        }

        if (model.CopyExistingPlan != null && !(model.CopyExistingPlan.Value))
        {
            return await Task.FromResult(RedirectToAction(_cropGroupsActionName, new { sessionId = model.SessionId }));
        }

        return await Task.FromResult(RedirectToAction("CopyPlanYears", new { sessionId = model.SessionId }));
    }

    [HttpGet]
    public async Task<IActionResult> CopyPlanYears(Guid? sessionId)
    {
        _logger.LogTrace("Crop Controller : CopyPlanYears() action called");
        PlanViewModel? model = _cropLogic.GetCropFromSession(sessionId);
        Error? error = null;

        try
        {
            if (model == null)
            {
                _logger.LogTrace("Crop Controller : CopyPlanYears() action called - CropData session is null");
                return RedirectToDashboard();
            }
            BindNMPTFarmIdAndNameForNavigation(model);

            foreach (var year in model.HarvestYear.Select(yr => yr.Year).ToList())
            {
                (List<HarvestYearPlanResponse> harvestYearPlanResponseForFilter, error) = await _cropLogic.FetchHarvestYearPlansByFarmId(year, Convert.ToInt32(_farmDataProtector.Unprotect(model.EncryptedFarmId)));
                if (harvestYearPlanResponseForFilter.Count > 0)
                {
                    var baseYearCrops = harvestYearPlanResponseForFilter.All(x => (x.IsBasePlan != null && (x.IsBasePlan.Value)));
                    if (baseYearCrops)
                    {
                        model.HarvestYear = model.HarvestYear.Where(x => x.Year != year).ToList();
                        _cropLogic.SetCropToSession(model);
                    }
                }
            }

            return View(model);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Crop Controller: Exception in CopyPlanYears() action : {Message} {StackTrace}", ex.Message, ex.StackTrace);
            TempData[_tempDataErrorKey] = string.Concat(error == null ? "" : error.Message, ex.Message);
            return RedirectToAction(_farmSummaryActionName, "Farm", new { sessionId = sessionId });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult CopyPlanYears(PlanViewModel model)
    {
        _logger.LogTrace("Crop Controller : CopyPlanYears() action posted");

        if (!model.CopyYear.HasValue)
        {
            ModelState.AddModelError("CopyYear", string.Format(Resource.MsgSelectANameOfFieldBeforeContinuing, Resource.lblYear.ToLower()));
        }
        BindNMPTFarmIdAndNameForNavigation(model);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        _cropLogic.SetCropToSession(model);
        if (model.IsCheckAnswer)
        {
            for (int i = 0; i < model.Crops?.Count; i++)
            {
                model.Crops[i].Year = model.Year.Value;
            }

            _cropLogic.SetCropToSession(model);
            return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
        }

        return RedirectToAction("CopyOrganicInorganicApplications", new { sessionId = model.SessionId });
    }

    [HttpGet]
    public async Task<IActionResult> CopyOrganicInorganicApplications(Guid? sessionId)
    {
        _logger.LogTrace("Crop Controller : CopyOrganicInorganicApplications() action called");
        PlanViewModel? model = _cropLogic.GetCropFromSession(sessionId);

        try
        {
            if (model == null)
            {
                _logger.LogTrace("Crop Controller : CopyOrganicInorganicApplications() action called - CropData session is null");
                return RedirectToDashboard();
            }
            BindNMPTFarmIdAndNameForNavigation(model);

            return View(model);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Crop Controller: Exception in CopyOrganicInorganicApplications() action : {Message} {StackTrace}", ex.Message, ex.StackTrace);
            TempData[_tempDataErrorKey] = ex.Message;
            return RedirectToAction(_farmSummaryActionName, "Farm", new { sessionId = sessionId });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult CopyOrganicInorganicApplications(PlanViewModel model)
    {
        _logger.LogTrace("Crop Controller : CopyOrganicInorganicApplications() action posted");
        if (model.OrganicInorganicCopy == null)
        {
            ModelState.AddModelError("OrganicInorganicCopy", string.Format(Resource.MsgSelectANameOfFieldBeforeContinuing, Resource.lblYear.ToLower()));
        }
        BindNMPTFarmIdAndNameForNavigation(model);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        _cropLogic.SetCropToSession(model);
        return RedirectToAction(_copyCheckAnswerActionName, new { sessionId = model.SessionId });
    }

    [HttpGet]
    public async Task<IActionResult> CopyCheckAnswer(Guid? sessionId)
    {
        _logger.LogTrace("Crop Controller : CopyOrganicInorganicApplications() action called");
        PlanViewModel? model = _cropLogic.GetCropFromSession(sessionId);
        try
        {
            if (model == null)
            {
                _logger.LogTrace("Crop Controller : CopyOrganicInorganicApplications() action called - CropData session is null");
                return RedirectToDashboard();
            }
            BindNMPTFarmIdAndNameForNavigation(model);

            model.IsCheckAnswer = true;
            _cropLogic.SetCropToSession(model);
            return await Task.FromResult(View(model));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Crop Controller: Exception in CopyOrganicInorganicApplications() action : {Message} {StackTrace}", ex.Message, ex.StackTrace);
            TempData[_tempDataErrorKey] = ex.Message;
            return await Task.FromResult(RedirectToAction(_farmSummaryActionName, "Farm", new { sessionId = sessionId }));
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CopyCheckAnswer(PlanViewModel model)
    {
        _logger.LogTrace("Crop Controller : CopyCheckAnswer() post action called");

        if (model != null)
        {
            if (model.CopyExistingPlan == null)
            {
                ModelState.AddModelError("CopyExistingPlan", Resource.lblWouldYouLikeToStartWithCopyOfPlanFromPreviousYearNotSet);
            }
            BindNMPTFarmIdAndNameForNavigation(model);

            if (model.CopyYear == null)
            {
                ModelState.AddModelError("CopyYear", string.Format(Resource.lblWhichPlanWouldYouLikeToCopyForNotSet, model.Year));
            }

            if (model.OrganicInorganicCopy == null)
            {
                ModelState.AddModelError("OrganicInorganicCopy", Resource.lblDoYouWantToIncludeOrganicMaterialInorganicFertiliserApplicationsNotSet);
            }


            if (!ModelState.IsValid)
            {
                return View(_copyCheckAnswerActionName, model);
            }

            Error? error = null;
            bool isOrganic = false;
            bool isFertiliser = false;
            isOrganic = (model.OrganicInorganicCopy & OrganicInorganicCopyOptions.OrganicMaterial) != 0;
            isFertiliser = (model.OrganicInorganicCopy & OrganicInorganicCopyOptions.InorganicFertiliser) != 0;
            (bool success, error) = await _cropLogic.CopyCropNutrientManagementPlan(Convert.ToInt32(_farmDataProtector.Unprotect(model.EncryptedFarmId)), model.Year ?? 0, model.CopyYear ?? 0, isOrganic, isFertiliser);

            if (string.IsNullOrWhiteSpace(error?.Message) && success)
            {
                return BackActionForCopyCheckAnswer(model, success);
            }
            else
            {
                TempData["ErrorCopyPlan"] = Resource.MsgWeCouldNotCreateYourPlanPleaseTryAgainLater;
                return RedirectToAction(_copyCheckAnswerActionName, new { sessionId = model.SessionId });
            }
        }
        return View(_copyCheckAnswerActionName, model);
    }

    public async Task<IActionResult> BackCopyCheckAnswer(Guid? sessionId)
    {
        _logger.LogTrace("Crop Controller : BackCopyCheckAnswer() action called");
        PlanViewModel? model = _cropLogic.GetCropFromSession(sessionId);
        if (model == null)
        {
            _logger.LogTrace("Crop Controller : BackCopyCheckAnswer() action called - CropData session is null");
            return RedirectToDashboard();
        }

        model.IsCheckAnswer = false;
        _cropLogic.SetCropToSession(model);
        return await Task.FromResult(RedirectToAction("CopyOrganicInorganicApplications", new { sessionId = sessionId }));
    }



    [HttpGet]
    public async Task<IActionResult> AddOrRemoveField(Guid? sessionId)
    {
        _logger.LogTrace("Crop Controller : AddOrRemoveField() get action called");
        PlanViewModel? model = _cropLogic.GetCropFromSession(sessionId);
        try
        {
            if (model == null)
            {
                _logger.LogTrace("Crop Controller : Session not found in AddOrRemoveField() get action");
                return RedirectToDashboard();
            }

            BindNMPTFarmIdAndNameForNavigation(model);
            (ViewBag.RemovableFields, ViewBag.NewlyAddedFields) = await SeparateFieldsAsync(model);
        }
        catch (Exception ex)
        {
            TempData[_errorOnSelectField] = ex.Message;
        }
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddOrRemoveField(PlanViewModel model)
    {
        _logger.LogTrace("Crop Controller : AddOrRemoveField() post action called");

        if (model.IsFieldToBeRemoved == null)
        {
            ModelState.AddModelError("IsFieldToBeRemoved", Resource.MsgSelectAnOptionBeforeContinuing);
        }
        BindNMPTFarmIdAndNameForNavigation(model);

        if (!ModelState.IsValid)
        {
            (ViewBag.RemovableFields, ViewBag.NewlyAddedFields) = await SeparateFieldsAsync(model);
            return View(model);
        }

        _cropLogic.SetCropToSession(model);

        if (model.IsFieldToBeRemoved.HasValue && model.IsFieldToBeRemoved.Value)
        {
            if (model.CropGroupId == (int)NMP.Commons.Enums.CropGroup.Grass)
            {
                return RedirectToAction(_currentSwardActionName, new { sessionId = model.SessionId });
            }
            return RedirectToAction(_sowingDateQuestion, new { sessionId = model.SessionId });
        }
        else
        {
            return RedirectToAction(_cropFields, new { sessionId = model.SessionId });
        }
    }

    private async Task<(List<HarvestYearPlanResponse>?, List<Field>?)> SeparateFieldsAsync(PlanViewModel model)
    {
        List<HarvestYearPlanResponse>? fieldsToBeRemoved = null;
        List<Field>? newFields = null;
        Error? error = null;
        int farmID = Convert.ToInt32(_farmDataProtector.Unprotect(model.EncryptedFarmId));

        //fetch all fields
        List<Field> fieldList = await _fieldLogic.FetchFieldsByFarmId(farmID);
        if (!string.IsNullOrWhiteSpace(model.EncryptedIsCropUpdate))
        {
            //fetch plan of this year
            (List<HarvestYearPlanResponse> harvestYearPlanResponseForFilter, error) = await _cropLogic.FetchHarvestYearPlansByFarmId(model.Year.Value, farmID);
            if (string.IsNullOrWhiteSpace(error?.Message) && harvestYearPlanResponseForFilter.Count > 0)
            {
                //filter the plan list based on the crop group
                harvestYearPlanResponseForFilter = harvestYearPlanResponseForFilter.Where(x => x.CropGroupName == model.PreviousCropGroupName).ToList();

                //Get the fields that we unchecked.
                var removableFields = harvestYearPlanResponseForFilter.Where(f => !model.FieldList.Contains(f.FieldID.ToString())).ToList();
                fieldsToBeRemoved = removableFields.Count > 0 ? removableFields : null;

                //Remove the fields that already have a plan from the field list.
                var fieldIdsToRemove = harvestYearPlanResponseForFilter
                    .Select(x => x.FieldID)
                    .ToList();
                var newlyAddedFields = fieldList.Where(field => !fieldIdsToRemove.Contains(field.ID.Value)).ToList();
                newlyAddedFields = newlyAddedFields.Where(x => model.FieldList.Contains(x.ID.Value.ToString())).ToList();
                newFields = newlyAddedFields.Count > 0 ? newlyAddedFields : null;

            }
        }

        return (fieldsToBeRemoved, newFields);
    }

    private async Task<List<Field>> GetFilteredFields(PlanViewModel model, int farmId, bool isCropUpdate)
    {
        var fields = await _fieldLogic.FetchFieldsByFarmId(farmId);

        if (!isCropUpdate)
            return fields;

        var (plans, error) =
            await _cropLogic.FetchHarvestYearPlansByFarmId(model.Year.Value, farmId);

        if ((error != null && !string.IsNullOrWhiteSpace(error.Message)) || plans.Count == 0)
            return fields;

        var fieldIds = plans
            .Where(x => x.CropGroupName == model.PreviousCropGroupName)
            .Select(x => x.FieldID)
            .ToList();

        return fields.Where(f => fieldIds.Contains(f.ID.Value)).ToList();
    }

    private static List<SelectListItem> MapToSelectList(List<Field> fields)
    {
        return fields.Select(f => new SelectListItem
        {
            Value = f.ID.ToString(),
            Text = f.Name
        }).ToList();
    }

    private async Task ApplySecondCropRules(PlanViewModel model, int farmId, bool isCropUpdate, List<SelectListItem> selectList)
    {
        var (plans, _) = await _cropLogic.FetchHarvestYearPlansByFarmId(model.Year ?? 0, farmId);

        var firstCropPlans = plans
            .Where(x => x.IsBasePlan != null && !x.IsBasePlan.Value)
            .ToList();

        var (allowedFields, removeFields) =
            await FetchAllowedFieldsForSecondCrop(
                firstCropPlans,
                model.Year ?? 0,
                model.CropTypeID ?? 0, model,
                isCropUpdate,
                model.Crops, model.FarmRB209CountryID ?? 3);

        if (isCropUpdate)
        {
            RemoveFields(selectList, removeFields);
            return;
        }

        ApplyHarvestFieldFiltering(selectList, plans, allowedFields);
    }

    private static void RemoveFields(List<SelectListItem> selectList,
    List<int> removeFieldIds)
    {
        foreach (var id in removeFieldIds)
        {
            selectList.RemoveAll(x => x.Value == id.ToString());
        }
    }

    private static void ApplyHarvestFieldFiltering(List<SelectListItem> selectList, List<HarvestYearPlanResponse> plans, List<int> allowedFields)
    {
        if (!plans.Any() && selectList.Count != 1)
            return;

        var harvestedFieldIds = plans
            .Select(x => x.FieldID.ToString())
            .ToList();

        selectList.RemoveAll(x =>
            harvestedFieldIds.Contains(x.Value) &&
            !allowedFields.Contains(int.Parse(x.Value)));
    }

    private async Task<List<object>> GetDefoliationDetails(PlanViewModel model)
    {
        (List<DefoliationSequenceResponse> defoliationSequenceResponses, _) = await _cropLogic.FetchDefoliationSequencesBySwardManagementIdAndNumberOfCut(
            model.SwardTypeId.Value,
            model.SwardManagementId ?? 0,
            model.CurrentSward == (int)NMP.Commons.Enums.CurrentSward.NewSward ? model.PotentialCut.Value + 1 : model.PotentialCut ?? 0,
            model.CurrentSward == (int)NMP.Commons.Enums.CurrentSward.NewSward,
            model.FarmRB209CountryID.Value);

        (List<PotentialCutResponse> potentialCuts, _) = await _cropLogic.FetchPotentialCutsBySwardTypeIdAndSwardManagementId(model.SwardTypeId ?? 0, model.SwardManagementId ?? 0);
        ViewBag.PotentialCuts = potentialCuts;

        var selectedDefoliationSequence = defoliationSequenceResponses.FirstOrDefault(x => x.DefoliationSequenceId == model.DefoliationSequenceId);
        var defoliationDetails = new List<object>();

        if (selectedDefoliationSequence?.DefoliationSequence != null)
        {
            List<DefaultFreshWeightYieldResponse> defaultFreshWeightYields = new List<DefaultFreshWeightYieldResponse>();
            if (model.DefoliationSequenceId != null)
            {
                (defaultFreshWeightYields, _) = await _cropLogic.FetchDefaultFreshWeightYieldsByDefoliationSequenceId(model.DefoliationSequenceId.Value);
            }
            foreach (var defaultFreshWeightYield in defaultFreshWeightYields.OrderBy(x => x.SequencePosition))
            {
                string defoliation = GetDefoliationName(defaultFreshWeightYield.SequencePosition - 1);

                defoliationDetails.Add(new
                {
                    FieldId = model.FieldID,
                    DefoliationNumber = defaultFreshWeightYield.SequencePosition,
                    Defoliation = defoliation,
                    CutOrGrazing = defaultFreshWeightYield.SequenceTypeName,
                    DisplayText = $"{defoliation} - {defaultFreshWeightYield.SequenceTypeName}",
                    Yield = defaultFreshWeightYield.SequenceType == "E" || defaultFreshWeightYield.Yield == null ? (int?)null : (int)Math.Round(defaultFreshWeightYield.Yield.Value)
                });
            }

        }

        ViewBag.FreshWeightYieldDetails = defoliationDetails;
        return defoliationDetails;
    }

    // resetToDefaults: true = always overwrite this field's yields with computed defaults (Default step).
    // false = only seed defaults if this field has nothing yet; never overwrite existing values (Manual step).
    // fieldIndex: index into model.Crops of the field being bound. FieldID/FieldName are derived from it because
    // they can be stale (e.g. after the Manual step moves on, or when going back), which bound the wrong field and
    // left the current field's FreshWeightYields null.
    private async Task BindFreshWeightYieldDetails(PlanViewModel model, int fieldIndex, bool resetToDefaults = true)
    {
        if (model.Crops != null && fieldIndex >= 0 && fieldIndex < model.Crops.Count)
        {
            model.FieldID = model.Crops[fieldIndex].FieldID;
            model.FieldName = model.Crops[fieldIndex].FieldName;
        }

        var defoliationDetails = await GetDefoliationDetails(model);

        model.FreshWeightYieldsPerField ??= new List<FreshWeightYieldForFieldViewModel>();

        var currentField = model.FreshWeightYieldsPerField.FirstOrDefault(x => x.FieldId == model.FieldID);
        if (currentField == null)
        {
            currentField = new FreshWeightYieldForFieldViewModel
            {
                FieldId = model.FieldID ?? 0,
                FieldName = model.FieldName,
                FreshWeightYields = new List<FreshWeightYieldViewModel>()
            };
            model.FreshWeightYieldsPerField.Add(currentField);
        }

        // Always guarantee a non-null list, even if defoliationDetails came back empty.
        currentField.FreshWeightYields ??= new List<FreshWeightYieldViewModel>();

        if (defoliationDetails.Count == 0)
        {
            return; // nothing to seed, but FreshWeightYields is now [] not null
        }

        if (resetToDefaults || currentField.FreshWeightYields.Count == 0)
        {
            currentField.FreshWeightYields.Clear();
            foreach (dynamic defo in defoliationDetails)
            {
                currentField.FreshWeightYields.Add(new FreshWeightYieldViewModel
                {
                    Position = defo.DefoliationNumber,
                    Yield = defo.Yield,
                    DefoliationSequenceName = defo.CutOrGrazing,
                    DefoliationName = defo.DisplayText
                });
            }
        }
    }

    [HttpGet]
    public async Task<IActionResult> FreshWeightYieldsDefault(string? q, Guid? sessionId)
    {
        _logger.LogTrace("Crop Controller : FreshWeightYieldsDefault() action called");

        PlanViewModel? model = _cropLogic.GetCropFromSession(sessionId);
        try
        {
            if (model == null)
            {
                _logger.LogTrace("Crop Controller : FreshWeightYieldsDefault() action called - CropData session is null");

                return RedirectToDashboard();
            }
            BindNMPTFarmIdAndNameForNavigation(model);
            List<int> fieldIds = model.Crops.Select(crop => crop.FieldID ?? 0).ToList();
            model.FreshWeightYieldsPerField ??= new List<FreshWeightYieldForFieldViewModel>();

            foreach (var crop in model.Crops)
            {
                int fieldId = crop.FieldID ?? 0;
                if (!model.FreshWeightYieldsPerField.Any(x => x.FieldId == fieldId))
                {
                    model.FreshWeightYieldsPerField.Add(new FreshWeightYieldForFieldViewModel { FieldId = fieldId, FieldName = crop.FieldName, FreshWeightYields = new List<FreshWeightYieldViewModel>() });
                }
            }

            bool isScotland = model.FarmRB209CountryID == (int)NMP.Commons.Enums.RB209Country.Scotland;

            (bool fetchFlowControl, IActionResult? fetchValue, _, List<GrassGrowthClassResponse>? grassGrowthClasses, List<GrassSiteClassResponse>? grassSiteClasses) =
                await FetchGrassClasses(fieldIds, isScotland);
            if (!fetchFlowControl && fetchValue != null)
            {
                return fetchValue;
            }
            await SetGrassClassViewBagAndYieldRange(model, grassGrowthClasses, grassSiteClasses, isScotland);

            if (string.IsNullOrWhiteSpace(q) && model.Crops != null && model.Crops.Count > 0)
            {
                model.FreshWeightDefaultEncryptedCounter = _fieldDataProtector.Protect(model.FreshWeightDefaultCounter.ToString());
                if (model.FreshWeightDefaultCounter == 0)
                {
                    model.FieldID = model.Crops[0].FieldID.Value;
                    model.FieldName = model.Crops[0].FieldName;
                }
                _cropLogic.SetCropToSession(model);
            }
            else if (!string.IsNullOrWhiteSpace(q) && (model.Crops != null && model.Crops.Count > 0))
            {
                int itemCount = Convert.ToInt32(_fieldDataProtector.Unprotect(q));
                int index = itemCount - 1;//index of list
                if (itemCount == 0)
                {
                    model.FreshWeightDefaultCounter = 0;
                    model.FreshWeightDefaultEncryptedCounter = string.Empty;
                    _cropLogic.SetCropToSession(model);
                    return RedirectToAction(_defoliationSequenceActionName, new { sessionId = model.SessionId });
                }
                model.FieldID = model.Crops[index].FieldID.Value;
                model.FieldName = (await _fieldLogic.FetchFieldByFieldId(model.Crops[index].FieldID.Value)).Name;
                model.FreshWeightDefaultCounter = index;
                model.FreshWeightDefaultEncryptedCounter = _fieldDataProtector.Protect(model.FreshWeightDefaultCounter.ToString());
            }

            await BindFreshWeightYieldDetails(model, model.FreshWeightDefaultCounter);

            _cropLogic.SetCropToSession(model);
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Crop Controller : Exception in FreshWeightYieldsDefault() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData[_grassGrowthClassError] = ex.Message;
            return RedirectToAction(_defoliationSequenceActionName, new { sessionId = sessionId });
        }

        _cropLogic.SetCropToSession(model);
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> FreshWeightYieldsDefault(PlanViewModel model)
    {
        _logger.LogTrace("Crop Controller : FreshWeightYieldsDefault() post action called");

        PlanViewModel? planViewModel = _cropLogic.GetCropFromSession(model.SessionId);
        if (planViewModel != null && planViewModel.FreshWeightYieldsPerField[planViewModel.FreshWeightDefaultCounter].IsFreshWeightYieldsDefault != model.FreshWeightYieldsPerField[model.FreshWeightDefaultCounter].IsFreshWeightYieldsDefault)
        {
            model.IsFreshWeightYieldsDefaultChange = true;
        }
        BindNMPTFarmIdAndNameForNavigation(model);

        List<int> fieldIds = model.Crops.Select(crop => crop.FieldID ?? 0).ToList();

        // The field being confirmed right now - BEFORE we move the pointer anywhere.
        int currentIndex = model.FreshWeightDefaultCounter;

        if (model.FreshWeightYieldsPerField[currentIndex].IsFreshWeightYieldsDefault == null)
        {
            ModelState.AddModelError($"FreshWeightYieldsPerField[{currentIndex}].IsFreshWeightYieldsDefault", Resource.MsgSelectAnOptionBeforeContinuing);
        }

        bool isScotland = model.FarmRB209CountryID == (int)NMP.Commons.Enums.RB209Country.Scotland;
        (bool fetchFlowControl, IActionResult? fetchValue, _, List<GrassGrowthClassResponse>? grassGrowthClasses, List<GrassSiteClassResponse>? grassSiteClasses) =
            await FetchGrassClasses(fieldIds, isScotland);

        if (!fetchFlowControl && fetchValue != null)
        {
            return fetchValue;
        }
        await SetGrassClassViewBagAndYieldRange(model, grassGrowthClasses, grassSiteClasses, isScotland);

        // model.FieldID is still THIS field - recompute/refresh its defaults.
        await BindFreshWeightYieldDetails(model, currentIndex);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        bool wantsDefaultValues = model.FreshWeightYieldsPerField[currentIndex].IsFreshWeightYieldsDefault == true;
        (bool flowControl, IActionResult? value) = RedirectForFarmWeightYieldsDefault(model, wantsDefaultValues);
        if (!flowControl && value != null)
        {
            return value;
        }

        // "Yes" - defaults already bound above. Advance to the next field.
        model.FreshWeightDefaultCounter++;
        model.FreshWeightManualCounter = model.FreshWeightDefaultCounter;

        if (currentIndex + 1 < model.Crops.Count)
        {
            model.FieldID = model.Crops[currentIndex + 1].FieldID.Value;
            model.FieldName = model.Crops[currentIndex + 1].FieldName;
        }

        model.FreshWeightDefaultEncryptedCounter = _fieldDataProtector.Protect(model.FreshWeightDefaultCounter.ToString());
        model.FreshWeightManualEncryptedCounter = _fieldDataProtector.Protect(model.FreshWeightManualCounter.ToString());
        _cropLogic.SetCropToSession(model);

        if (model.IsCheckAnswer && (!model.IsAnyChangeInField) && (!model.IsQuestionChange) && (!model.IsCropGroupChange) && (!model.IsCropTypeChange) &&!model.IsPermanentSwardChange&& !model.IsSwardManagementChange && !model.IsPotentialCutChange)
        {
            return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
        }

        if (model.FreshWeightDefaultCounter == model.Crops.Count)
        {
            // All fields answered "Yes" (or finished) - move past this whole step.
            IActionResult? redirectResult = await HandlePreviousGrassManagementRedirect(model);
            if (redirectResult != null)
            {
                return redirectResult;
            }
            return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
        }

        // More fields to confirm - reload Default GET, now pointing at the next field.
        return RedirectToAction(_freshWeightYieldsDefault, new { sessionId = model.SessionId });
    }

    private (bool flowControl, IActionResult? value) RedirectForFarmWeightYieldsDefault(PlanViewModel model, bool wantsDefaultValues)
    {
        if (!wantsDefaultValues)
        {
            // Manual step must point at the field just answered "No". The counters can be out of step
            // (e.g. after coming back from Check Answer), so set it explicitly instead of relying on its old value.
            model.FreshWeightManualCounter = model.FreshWeightDefaultCounter;
            model.FreshWeightManualEncryptedCounter = _fieldDataProtector.Protect(model.FreshWeightManualCounter.ToString());
            model.FreshWeightDefaultCounter++;
            model.FreshWeightDefaultEncryptedCounter = _fieldDataProtector.Protect(model.FreshWeightDefaultCounter.ToString());
            _cropLogic.SetCropToSession(model);

            if (model.IsCheckAnswer && !model.IsCropGroupChange && !model.IsAnyChangeInField && !model.IsCurrentSwardChange && !model.IsPermanentSwardChange && !model.IsFreshWeightYieldsDefaultChange&&!model.IsSwardManagementChange)
            {
                return (flowControl: false, value: RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId }));
            }

            return (flowControl: false, value: RedirectToAction(_freshWeightYieldsManual, new { sessionId = model.SessionId }));
        }

        return (flowControl: true, value: null);
    }

    [HttpGet]
    public async Task<IActionResult> FreshWeightYieldsManual(string? q, Guid? sessionId)
    {
        _logger.LogTrace("Crop Controller : FreshWeightYieldsManual() action called");

        PlanViewModel? model = _cropLogic.GetCropFromSession(sessionId);
        try
        {
            if (model == null)
            {
                return RedirectToDashboard();
            }
            BindNMPTFarmIdAndNameForNavigation(model);
            if (string.IsNullOrWhiteSpace(q) && model.Crops != null && model.Crops.Count > 0)
            {
                model.FreshWeightManualEncryptedCounter = _fieldDataProtector.Protect(model.FreshWeightManualCounter.ToString());
                if (model.FreshWeightManualCounter == 0)
                {
                    model.FieldID = model.Crops[0].FieldID.Value;
                    model.FieldName = model.Crops[0].FieldName;
                }
                _cropLogic.SetCropToSession(model);
            }
            else if (!string.IsNullOrWhiteSpace(q) && (model.Crops != null && model.Crops.Count > 0))
            {
                int itemCount = Convert.ToInt32(_fieldDataProtector.Unprotect(q));
                int index = itemCount - 1;//index of list
                if (itemCount == 0)
                {
                    model.FreshWeightManualCounter = 0;
                    model.FreshWeightManualEncryptedCounter = string.Empty;
                    _cropLogic.SetCropToSession(model);
                    return RedirectToAction(_freshWeightYieldsDefault, new { sessionId = model.SessionId });
                }
                model.FieldID = model.Crops[index].FieldID.Value;
                model.FieldName = (await _fieldLogic.FetchFieldByFieldId(model.Crops[index].FieldID.Value)).Name;
                model.FreshWeightManualCounter = index;
                model.FreshWeightManualEncryptedCounter = _fieldDataProtector.Protect(model.FreshWeightManualCounter.ToString());
            }

            await BindFreshWeightYieldDetails(model, model.FreshWeightManualCounter, resetToDefaults: false);

            _cropLogic.SetCropToSession(model);
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Crop Controller : Exception in FreshWeightYieldsDefault() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData[_grassGrowthClassError] = ex.Message;
            return RedirectToAction(_defoliationSequenceActionName, new { sessionId = sessionId });
        }

        _cropLogic.SetCropToSession(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> FreshWeightYieldsManual(PlanViewModel model)
    {
        _logger.LogTrace("Crop Controller : FreshWeightYieldsManual() post action called");

        for (int i = 0; i < model.FreshWeightYieldsPerField[model.FreshWeightManualCounter].FreshWeightYields.Count; i++)
        {
            var yield = model.FreshWeightYieldsPerField[model.FreshWeightManualCounter].FreshWeightYields[i];

            bool isEstablishment = yield.DefoliationSequenceName.Equals("Establishment");

            if (!isEstablishment && yield.Yield == null)
            {
                ModelState.AddModelError(
                    $"FreshWeightYieldsPerField[{model.FreshWeightManualCounter}].FreshWeightYields[{i}].Yield",
                    string.Format(Resource.MsgEnterFreshWeightYield, model.FreshWeightYieldsPerField[model.FreshWeightManualCounter].FreshWeightYields[i].DefoliationName));
            }
            else if (yield.Yield.HasValue && (yield.Yield.Value < 1 || yield.Yield.Value > 100 || yield.Yield.Value % 1 != 0))
            {
                ModelState.AddModelError(
                    $"FreshWeightYieldsPerField[{model.FreshWeightManualCounter}].FreshWeightYields[{i}].Yield",
                    Resource.lblEnterAWholeNumberBetween1And100);
            }
        }
        BindNMPTFarmIdAndNameForNavigation(model);

        if (!ModelState.IsValid)
        {
            // Only refresh the ViewBag reference/labels - do NOT touch model.FreshWeightYieldsPerField,
            // it already holds what the user just typed (including the invalid entry).
            await GetDefoliationDetails(model);
            return View(model);
        }

        ValidateGrassGrowthClassProperties(model);

        model.FreshWeightManualCounter = model.FreshWeightManualCounter + 1;

        if (model.FreshWeightManualCounter + 1 < model.Crops.Count)
        {
            model.FieldID = model.Crops[model.FreshWeightManualCounter + 1].FieldID.Value;
            model.FieldName = model.Crops[model.FreshWeightManualCounter + 1].FieldName;
        }

        model.FreshWeightManualEncryptedCounter = _fieldDataProtector.Protect(model.FreshWeightManualCounter.ToString());
        _cropLogic.SetCropToSession(model);

        if (model.IsCheckAnswer && (!model.IsAnyChangeInField) && (!model.IsQuestionChange) && (!model.IsCropGroupChange) && (!model.IsCropTypeChange)&&(!model.IsPermanentSwardChange) && (!model.IsSwardManagementChange) && (!model.IsPotentialCutChange))
        {
            return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
        }

        if (model.FreshWeightDefaultCounter == model.Crops.Count)
        {
            IActionResult? redirectResult = await HandlePreviousGrassManagementRedirect(model);
            if (redirectResult != null)
            {
                return redirectResult;
            }
            return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
        }

        // Loop back to Default GET for the next field.
        return RedirectToAction(_freshWeightYieldsDefault, new { sessionId = model.SessionId });
    }

    [HttpGet]
    public async Task<IActionResult> PreviousGrassManagement(string? q, Guid? sessionId)
    {
        _logger.LogTrace($"Field Controller: PreviousGrassManagement() action called.");
        PlanViewModel? model = _cropLogic.GetCropFromSession(sessionId);
        if (model == null)
        {
            _logger.LogTrace("SoilAnalysisController: Session expired in PreviousGrassManagement() action.");
            return RedirectToDashboard();
        }
        BindNMPTFarmIdAndNameForNavigation(model);

        try
        {
            List<CropInfoOneResponse> cropInfoOneList = await _cropLogic.FetchCropInfoOneByCropTypeId(model.CropTypeID ?? 0, model.FarmRB209CountryID);
            ViewBag.CropInfoOneList = cropInfoOneList;
            model.IsPreviousGrassManaged = true;
            await GetPreviousGrassManagementListAsync(model);

            IActionResult? backRedirect = await BindPreviousGrassCounter(model, q);
            if (backRedirect != null)
            {
                return backRedirect;
            }
        }
        catch (Exception ex)
        {
            TempData["PreviousGrassManagementError"] = ex.Message;
            return RedirectToAction(_previousGrassManagement, new { sessionId = model.SessionId });
        }
        _cropLogic.SetCropToSession(model);

        return await ResolvePreviousGrassManagementResultAsync(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PreviousGrassManagement(PlanViewModel model)
    {
        _logger.LogTrace("Field Controller: PreviousGrassManagement() post action called.");

        if (model.Crops[model.PreviousGrassCurrentCounter].PreviousGrass == null)
        {
            ModelState.AddModelError($"Crops[{model.PreviousGrassCurrentCounter}].PreviousGrass", Resource.MsgSelectAnOptionBeforeContinuing);
        }

        BindNMPTFarmIdAndNameForNavigation(model);
        if (!ModelState.IsValid)
        {
            await GetPreviousGrassManagementListAsync(model);
            return View(model);
        }

        MoveToNextCrop(model);

        model.PreviousGrassEncryptedCounter =
            _fieldDataProtector.Protect(model.PreviousGrassCurrentCounter.ToString());
        _cropLogic.SetCropToSession(model);

        if (ShouldRedirectToCheckAnswer(model))
        {
            return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
        }

        await GetPreviousGrassManagementListAsync(model);
        return await ResolveNextPreviousGrassManagementAsync(model);
    }
    // Returns a redirect when the user navigates back past the first field; otherwise null.
    private async Task<IActionResult?> BindPreviousGrassCounter(PlanViewModel model, string? q)
    {
        if (model.Crops == null || model.Crops.Count == 0)
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(q))
        {
            BindPreviousGrassForCurrentCounter(model);
            return null;
        }

        int itemCount = Convert.ToInt32(_fieldDataProtector.Unprotect(q));
        int index = itemCount - 1;//index of list
        if (itemCount == 0)
        {
            model.PreviousGrassCurrentCounter = 0;
            model.PreviousGrassEncryptedCounter = string.Empty;
            _cropLogic.SetCropToSession(model);
            string backPage = PreviousGrassCurrentCounterZeroBack(model);
            return RedirectToAction(backPage, new { sessionId = model.SessionId });
        }

        index = await FindPreviousGrassManagementIndexBackwardsAsync(model, index);
        if (index < 0)
        {
            model.PreviousGrassCurrentCounter = 0;
            model.PreviousGrassEncryptedCounter = string.Empty;
            _cropLogic.SetCropToSession(model);
            return RedirectToAction(PreviousGrassCurrentCounterZeroBack(model), new { sessionId = model.SessionId });
        }

        model.FieldID = model.Crops[index].FieldID.Value;
        model.FieldName = (await _fieldLogic.FetchFieldByFieldId(model.Crops[index].FieldID.Value)).Name;
        model.PreviousGrassCurrentCounter = index;
        model.PreviousGrassEncryptedCounter = _fieldDataProtector.Protect(model.PreviousGrassCurrentCounter.ToString());
        return null;
    }

    // Walks back from startIndex to the nearest field that actually shows the question; -1 if none.
    private async Task<int> FindPreviousGrassManagementIndexBackwardsAsync(PlanViewModel model, int startIndex)
    {
        (List<GrassInPrevOrArableInNextYearResponse>? infoList, Error? error) =
            await _cropLogic.CheckIsGrassInPrevOrArableInNextYearAsync(model.Crops, model.Year ?? 0);

        if (!string.IsNullOrWhiteSpace(error?.Message) || infoList == null)
        {
            return startIndex;
        }

        for (int i = startIndex; i >= 0; i--)
        {
            var info = infoList.FirstOrDefault(x => x.FieldId == model.Crops[i].FieldID);
            if (info == null)
            {
                continue;
            }

            bool isCropGrass = model.Crops[i].CropTypeID == (int)NMP.Commons.Enums.CropTypes.Grass;
            bool required = isCropGrass ? info.IsArableInNextYear == true : info.IsGrassInPrevYear == true;
            if (required)
            {
                return i;
            }
        }

        return -1;
    }

    private void BindPreviousGrassForCurrentCounter(PlanViewModel model)
    {
        model.PreviousGrassEncryptedCounter = _fieldDataProtector.Protect(model.PreviousGrassCurrentCounter.ToString());
        if (model.PreviousGrassCurrentCounter == 0)
        {
            model.FieldID = model.Crops[0].FieldID.Value;
            model.FieldName = model.Crops[0].FieldName;
        }
        _cropLogic.SetCropToSession(model);
    }

    private async Task<IActionResult> ResolvePreviousGrassManagementResultAsync(PlanViewModel model)
    {
        (List<GrassInPrevOrArableInNextYearResponse>? grassInPrevOrArableInNextYearList, Error? error) =
            await _cropLogic.CheckIsGrassInPrevOrArableInNextYearAsync(model.Crops, model.Year ?? 0);

        if (!string.IsNullOrWhiteSpace(error?.Message) || grassInPrevOrArableInNextYearList == null)
        {
            return View(_previousGrassManagement, model);
        }

        bool isCurrentCropGrass = model.CropTypeID == (int)NMP.Commons.Enums.CropTypes.Grass;
        var currentInfo = grassInPrevOrArableInNextYearList[model.PreviousGrassCurrentCounter];
        bool isManagementRequired = isCurrentCropGrass
            ? currentInfo?.IsArableInNextYear == true
            : currentInfo?.IsGrassInPrevYear == true;

        if (isManagementRequired)
        {
            return View(model);
        }

        model.PreviousGrassCurrentCounter++;
        model.PreviousGrassEncryptedCounter = _fieldDataProtector.Protect(model.PreviousGrassCurrentCounter.ToString());
        _cropLogic.SetCropToSession(model);
        return RedirectToAction(_previousGrassManagement, new { sessionId = model.SessionId });
    }



    private async Task<IActionResult> ResolveNextPreviousGrassManagementAsync(PlanViewModel model)
    {
        (List<GrassInPrevOrArableInNextYearResponse>? grassInPrevOrArableInNextYearList, Error? error) =
            await _cropLogic.CheckIsGrassInPrevOrArableInNextYearAsync(model.Crops, model.Year ?? 0);

        if (!string.IsNullOrWhiteSpace(error?.Message) || grassInPrevOrArableInNextYearList == null)
        {
            return View(model);
        }

        var grassInfo = grassInPrevOrArableInNextYearList.FirstOrDefault(x => x.FieldId == model.Crops[model.PreviousGrassCurrentCounter].FieldID);
        if (grassInfo == null || IsPreviousGrassManagementRequired(grassInfo, model))
        {
            return View(model);
        }

        model.PreviousGrassCurrentCounter++;
        model.PreviousGrassEncryptedCounter = _fieldDataProtector.Protect(model.PreviousGrassCurrentCounter.ToString());
        if (model.PreviousGrassCurrentCounter == model.Crops.Count)
        {
            return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
        }

        return View(model);
    }

    private static string PreviousGrassCurrentCounterZeroBack(PlanViewModel model)
    {
        string action = string.Empty;
        if (model.CropInfo2 != null)
        {
            action = "CropInfoTwo";
        }
        if (model.CropInfo1 != null)
        {
            action = _cropInfoOne;
        }
        return action;
    }
    private static void MoveToNextCrop(PlanViewModel model)
    {
        for (int i = 0; i < model.Crops.Count; i++)
        {
            if (model.FieldID != model.Crops[i].FieldID.Value)
            {
                continue;
            }

            model.PreviousGrassCurrentCounter++;
            if (i + 1 < model.Crops.Count)
            {
                model.FieldID = model.Crops[i + 1].FieldID.Value;
            }

            return;
        }
    }

    private static bool ShouldRedirectToCheckAnswer(PlanViewModel model)
    {
        bool noChanges = !model.IsAnyChangeInField
                      && !model.IsQuestionChange
                      && !model.IsCropGroupChange
                      && !model.IsCropTypeChange;

        // All crops processed -> always go to check answer (the original inner
        // IsCheckAnswer check returned the same destination, so it was redundant).
        return (model.IsCheckAnswer && noChanges)
            || model.PreviousGrassCurrentCounter == model.Crops.Count;
    }

    private async Task GetPreviousGrassManagementListAsync(PlanViewModel model)
    {
        (List<PreviousGrassResponse>? previousGrassesList, _) =
            await _previousCroppingLogic.FetchPreviousGrassList();

        if (previousGrassesList != null)
        {
            ViewBag.PreviousGrassManagementList = previousGrassesList
                .Where(x => x.CountryId == model.FarmRB209CountryID.ToString() && x.PreviousGrassId != (int)NMP.Commons.Enums.PerviousGrassManagements.NotAGrassland && x.PreviousGrassId != (int)NMP.Commons.Enums.PerviousGrassManagements.NotGrassInPreviousHarvestYear)
                .ToList();
        }
    }


    [HttpGet]
    public async Task<IActionResult> IsPermanentSward(string? q, Guid? sessionId)
    {
        _logger.LogTrace($"Field Controller: IsPermanentSward() action called.");
        PlanViewModel? model = _cropLogic.GetCropFromSession(sessionId);
        try
        {
            if (model == null)
            {
                return RedirectToDashboard();
            }
            BindNMPTFarmIdAndNameForNavigation(model);
        }
        catch (Exception ex)
        {
            TempData["IsPermanentSwardError"] = ex.Message;
            return RedirectToAction(_isPermanentSward, new { sessionId = sessionId });
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> IsPermanentSward(PlanViewModel model)
    {
        _logger.LogTrace($"Field Controller: IsPermanentSward() post action called.");

        try
        {

            if (model.IsPermanentSward == null)
            {
                ModelState.AddModelError(_isPermanentSward, Resource.MsgSelectAnOptionBeforeContinuing);
            }

            BindNMPTFarmIdAndNameForNavigation(model);
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (model.IsCheckAnswer)
            {
                PlanViewModel? planViewModel = _cropLogic.GetCropFromSession(model.SessionId) ?? new PlanViewModel();

                if (planViewModel.IsPermanentSward == model.IsPermanentSward && !model.IsAnyChangeInField)
                {
                    return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
                }
                if (planViewModel.IsPermanentSward != null && planViewModel.IsPermanentSward != model.IsPermanentSward)
                {
                    model.IsPermanentSwardChange = true;
                }
            }

            if (model.IsPermanentSwardChange && (!model.IsCropTypeChange && !model.IsCropGroupChange))
            {
                model = await BindDefoliationSequenceForCurrentSward(model);
            }

            _cropLogic.SetCropToSession(model);
            return RedirectIsPermanentSward(model);
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Crop Controller : Exception in IsPermanentSward() post action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["IsPermanentSwardError"] = ex.Message;
            return RedirectToAction(_isPermanentSward, new { sessionId = model.SessionId });
        }

    }

    private IActionResult RedirectIsPermanentSward(PlanViewModel model)
    {
        if (model.IsPermanentSward == false)
        {
            return RedirectToAction("CurrentSward", new { sessionId = model.SessionId });
        }
        else
        {
            model.CurrentSward = null;
            model.GrassSeason = null;
            model.SowingDateQuestion = null;
            model.SowingDate = null;
            _cropLogic.SetCropToSession(model);
            if (model.IsCheckAnswer && (!model.IsFieldToBeRemoved.HasValue))
            {
                if (model.SwardTypeId == null || model.Crops.Any(x => x.Yield == null))
                {
                    return RedirectToAction(_swardType, new { sessionId = model.SessionId });
                }
                return RedirectToAction(_checkAnswerActionName, new { sessionId = model.SessionId });
            }
            else
            {
                return RedirectToAction(_swardType, new { sessionId = model.SessionId });
            }
        }
    }
    private async Task<IActionResult?> HandlePreviousGrassManagementRedirect(PlanViewModel model)
    {
        if (model.FarmRB209CountryID == (int)NMP.Commons.Enums.RB209Country.Scotland)
        {
            (bool flowControl, IActionResult value) =
                await CheckPreviousGrassManagementRedirect(model);

            if (!flowControl)
            {
                return value;
            }
        }

        return null;
    }
}