using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Newtonsoft.Json;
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
using OpenTelemetry.Trace;
using StackExchange.Redis;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using Enums = NMP.Commons.Enums;
using Error = NMP.Commons.ServiceResponses.Error;
namespace NMP.Portal.Controllers;

[Authorize]
public class ReportController(ILogger<ReportController> logger, IDataProtectionProvider dataProtectionProvider,
     IReportLogic reportLogic, IStorageCapacityLogic storageCapacityLogic, IReportLogicDependencies dependencies) : Controller
{
    private readonly ILogger<ReportController> _logger = logger;
    private readonly IDataProtector _reportDataProtector = dataProtectionProvider.CreateProtector("NMP.Portal.Controllers.ReportController");
    private readonly IDataProtector _farmDataProtector = dataProtectionProvider.CreateProtector("NMP.Portal.Controllers.FarmController");
    private readonly IFarmLogic _farmLogic = dependencies.FarmLogic;
    private readonly IFieldLogic _fieldLogic = dependencies.FieldLogic;
    private readonly ICropLogic _cropLogic = dependencies.CropLogic;
    private readonly IOrganicManureLogic _organicManureLogic = dependencies.OrganicManureLogic;
    private readonly IReportLogic _reportLogic = reportLogic;
    private readonly IStorageCapacityLogic _storageCapacityLogic = storageCapacityLogic;
    private readonly IWarningLogic _warningLogic = dependencies.WarningLogic;
    private readonly IMannerLogic _mannerLogic = dependencies.MannerLogic;
    private readonly IScotlandNMaxValueLogic _scotlandNMaxValueLogic = dependencies.ScotlandNMaxValueLogic;
    private readonly string _error = "Error";
    private readonly string _numberInJanuary = "NumbersInJanuary";
    private readonly string _reportDataSessionKey = "ReportData";
    private readonly string _errorOnYear = "ErrorOnYear";
    private readonly string _errorOnReportOptions = "ErrorOnReportOptions";
    private readonly string _errorOnSelectField = "ErrorOnSelectField";
    private readonly string _isAnyLivestockNumber = "IsAnyLivestockNumber";
    private readonly string _farmListAction = "FarmList";
    private readonly string _reportOptionsAction = "ReportOptions";
    private readonly string _nVZComplianceReportsAction = "NVZComplianceReports";
    private readonly string _exportFieldsOrCropTypeAction = "ExportFieldsOrCropType";
    private readonly string _stringFormat = "{0} {1}";
    private readonly string _tempDataForSuccessMsg = "succesMsgContent1";
    private readonly string _isGrasslandDerogation = "IsGrasslandDerogation";
    private readonly string _livestockManureNitrogenReportChecklist = "LivestockManureNitrogenReportChecklist";
    private readonly string _tempDataErrorOnLivestockManureNitrogenReport = "ErrorOnLivestockManureNitrogenReportChecklist";
    private readonly string _manageImportExportAction = "ManageImportExport";
    private readonly string _isAnyLivestockImportAction = "IsAnyLivestockImport";
    private readonly string _isAnyLivestockExportAction = "IsAnyLivestockExport";
    private readonly string _importExportOptionAction = "ImportExportOption";
    private readonly string _livestockImportExportCheckAnswerAction = "LivestockImportExportCheckAnswer";
    private readonly string _tempDataErrorOnImportExportOption = "ErrorOnImportExportOption";
    private readonly string _tempDataManageImportExportError = "ManageImportExportError";
    private readonly string _tempDataLivestockImportExportDate = "LivestockImportExportDate";
    private readonly string _livestockQuantity = "LivestockQuantity";
    private readonly string _farmSummaryAction = "FarmSummary";
    private readonly string _dryMatterPercent = "DryMatterPercent";
    private readonly string _uricAcid = "UricAcid";
    private readonly string _previousSessionName = "LivestockImportExportDataBeforeUpdate";
    private readonly string _livestockCheckAnswerAction = "LivestockCheckAnswer";
    private readonly string _manageLivestockAction = "ManageLivestock";
    private readonly string _tempDataErrorOnLivestockGroup = "ErrorOnLivestockGroup";
    private readonly string _livestockNumberQuestion = "LivestockNumberQuestion";
    private readonly string _averageNumber = "AverageNumber";
    private readonly string _occupancyAndStandard = "OccupancyAndStandard";
    private readonly string _occupancy = "Occupancy";
        private readonly string _nitrogenStandard = "NitrogenStandard";
    private readonly string _report = "Report";
    private readonly string _farmAreaForLivestockManureAction = "FarmAreaForLivestockManure";
    private readonly string _averageOccupancy = "AverageOccupancy";
    private readonly string _manureType = "ManureType";
    private readonly string _livestockManualNutrientValue = "LivestockManualNutrientValue";
    private void BindNMPTFarmIdAndNameForNavigation(ReportViewModel? model)
    {

        ViewBag.NMPTFarmId = model?.EncryptedFarmId;
        ViewBag.NMPTFarmName = model?.FarmName;

    }
    private ReportViewModel?  GetReportDataFromSession(Guid? sessionId)
    {
        return _reportLogic.GetReportDataFromSession(sessionId);
    }

    private void SetReportDataToSession(ReportViewModel reportData)
    {
        _reportLogic.SetReportDataToSession(reportData);
    }

    private void RemoveReportDataFromSession(Guid? sessionId)
    {
            _reportLogic.RemoveReportDataFromSession(sessionId);
    }
    public IActionResult Index()
    {
        _logger.LogTrace($"Report Controller : Index() action called");
        return View();
    }



    private IActionResult RdirectForExportFieldOrCropTypeException(ReportViewModel model, Exception ex)
    {
        if ((model.IsComingFromPlan.HasValue && (!model.IsComingFromPlan.Value)))
        {
            TempData[_errorOnYear] = ex.Message;
            return RedirectToAction("Year", new {sessionId=model.SessionId});
        }
        else
        {
            if (model.ReportOption == (int)NMP.Commons.Enums.ReportOption.FieldRecordsAndPlan)
            {
                TempData[_errorOnReportOptions] = ex.Message;
                return RedirectToAction(_reportOptionsAction, new { sessionId = model.SessionId });
            }
            else
            {
                TempData["ErrorOnNVZComplianceReports"] = ex.Message;
                return RedirectToAction(_nVZComplianceReportsAction, new { sessionId = model.SessionId });
            }
        }
    }
    [HttpGet]
    public async Task<IActionResult> ExportFieldsOrCropType(Guid? sessionId)
    {
        _logger.LogTrace("Report Controller : ExportFieldsOrCropType() action called");
        ReportViewModel? model = GetReportDataFromSession(sessionId);
        if (model == null)
        {
            return RedirectToAction(_farmListAction, "Farm", new { sessionId = sessionId });
        }
        BindNMPTFarmIdAndNameForNavigation(model);
        try
        {
            await SetViewBagDataForExportFieldsOrCropType(model);
            if (ViewBag.NoPlan == null && ViewBag.NoField == null)
            {
                if (model.FieldAndPlanReportOption != null && model.FieldAndPlanReportOption == (int)NMP.Commons.Enums.FieldAndPlanReportOption.CropFieldManagementReport)
                {
                    await BindFieldForCropReport(model);
                }
                else
                {
                    List<HarvestYearPlanResponse>? cropTypeList = await BindCropTypeForNmax(model);
                    if (cropTypeList == null || !cropTypeList.Any())
                    {
                        return RedirectExportFieldsOrCropType(model);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in ExportFieldsOrCropType() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            return RdirectForExportFieldOrCropTypeException(model, ex);
        }
        return View(model);
    }
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ExportFieldsOrCropType(ReportViewModel model)
    {
        _logger.LogTrace("Report Controller : ExportFieldsOrCropType() post action called");
        try
        {
            ValidateFieldOrCropSelection(model);
            SetReportDataToSession(model);
            BindNMPTFarmIdAndNameForNavigation(model);
            if (!ModelState.IsValid)
            {
                if (model.FieldAndPlanReportOption != null && model.FieldAndPlanReportOption == (int)NMP.Commons.Enums.FieldAndPlanReportOption.CropFieldManagementReport)
                {
                    await BindFieldForCropReport(model);
                }
                else
                {
                    await BindCropTypeForNmax(model);
                }
                return View(model);
            }

            if (model.Country == (int)NMP.Commons.Enums.FarmCountry.Scotland && model.NVZReportOption == (int)NMP.Commons.Enums.NvzReportOption.NmaxReport)
            {
                await ExpandWinterOilseedRapeSelection(model);
            }
            SetReportDataToSession(model);
            if (model.FieldAndPlanReportOption != null && model.FieldAndPlanReportOption == (int)NMP.Commons.Enums.FieldAndPlanReportOption.CropFieldManagementReport)
            {
                return RedirectToAction("CropAndFieldManagement", new {sessionId=model.SessionId});
            }
            else
            {
                if (await IsAnyCropTypeForAverageYield(model) && model.Country == (int)NMP.Commons.Enums.FarmCountry.Scotland)
                {
                    return RedirectToAction("FarmAverageYieldAdjustment", new { sessionId = model.SessionId });
                }
                model.IsFarmAverageYieldAdjustment = null;
                model.FarmAverageYields = null;
                SetReportDataToSession(model);
                return RedirectToAction("NMaxReport", new { sessionId = model.SessionId });
            }
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in ExportFieldsOrCropType() post action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData[_errorOnSelectField] = ex.Message;
            return View(model);
        }
    }

    private async Task<List<HarvestYearPlanResponse>?> BindCropTypeForNmax(ReportViewModel model)
    {
        //fetch field
        Error? error = null;
        List<HarvestYearPlanResponse>? cropTypeList = null;
        (FarmResponse? farm, error) = await _farmLogic.FetchFarmByIdAsync(model.FarmId.Value);
        if (string.IsNullOrWhiteSpace(error?.Message) && farm != null)
        {
            (cropTypeList, error) = await _cropLogic.FetchHarvestYearPlansByFarmId(model.Year.Value, model.FarmId.Value);
            if (string.IsNullOrWhiteSpace(error?.Message) && cropTypeList != null && cropTypeList.Count > 0)
            {
                cropTypeList = await FilterNonNVZFieldsList(cropTypeList, model.FarmId.Value);
                if (cropTypeList != null && cropTypeList.Any())
                {
                    cropTypeList = await AddOrRemoveCropTypeItems(farm.CountryID.Value, cropTypeList, error);
                    if (cropTypeList.Count > 0)
                    {
                        //grouping of same type crops into one crop for nmax reporting
                        await BindViewBagForNMax(farm.CountryID.Value, cropTypeList);
                    }
                    else
                    {
                        return cropTypeList;
                    }
                }
                else
                {
                    return cropTypeList;
                }
            }
        }
        return cropTypeList;
    }

    private async Task<List<HarvestYearPlanResponse>?> FilterNonNVZFieldsList(List<HarvestYearPlanResponse>? cropTypeList, int farmId)
    {
        List<HarvestYearPlanResponse> filteredList = new List<HarvestYearPlanResponse>();
        (_, List<Field> fieldList) = await _fieldLogic.FetchFieldByFarmId(farmId, Resource.lblTrue);
        if (cropTypeList != null)
        {
            foreach (var cropType in cropTypeList)
            {
                Field field = fieldList.FirstOrDefault(f => f.ID == cropType.FieldID);
                if (field != null && (!field.IsWithinNVZ.Value))
                {
                    filteredList.Add(cropType);
                }
            }
            if (filteredList.Count > 0)
            {
                // Remove all matching cropTypes from cropTypeList
                cropTypeList.RemoveAll(ct => filteredList.Contains(ct));
            }
        }
        return cropTypeList;
    }
    private async Task BindFieldForCropReport(ReportViewModel model)
    {
        (List<HarvestYearPlanResponse> fieldList, Error? error) = await _cropLogic.FetchHarvestYearPlansByFarmId(model.Year.Value, model.FarmId.Value);
        if (string.IsNullOrWhiteSpace(error?.Message))
        {
            var SelectListItem = fieldList.Select(f => new SelectListItem
            {
                Value = f.FieldID.ToString(),
                Text = f.FieldName
            }).ToList();
            ViewBag.fieldList = SelectListItem.DistinctBy(x => x.Text).OrderBy(x => x.Text).ToList();
        }
    }

    private IActionResult RedirectExportFieldsOrCropType(ReportViewModel model)
    {
        if ((model.IsComingFromPlan.HasValue && (!model.IsComingFromPlan.Value)))
        {
            if (model.ReportOption == (int)NMP.Commons.Enums.ReportOption.FarmAndFieldDetailsForNVZRecord)
            {
                ViewBag.NMaxReportNotAvailable = true;
                ViewBag.FarmOrFieldNotInNVZ = true;
                return View(model);
            }
            else
            {
                ViewBag.Years = GetReportYearsList();
                TempData[_errorOnYear] = string.Format(Resource.lblNoCropTypesAvailable, model.Year);
                return View("Year", model);
            }
        }
        else
        {
            if (model.ReportOption == (int)NMP.Commons.Enums.ReportOption.FieldRecordsAndPlan)
            {
                TempData[_errorOnReportOptions] = string.Format(Resource.lblNoCropTypesAvailable, model.Year);
                return RedirectToAction(_reportOptionsAction, new { sessionId = model.SessionId });
            }
            else
            {
                ViewBag.NMaxReportNotAvailable = true;
                ViewBag.FarmOrFieldNotInNVZ = true;
                return View(model);
            }
        }
    }

    private async Task BindViewBagForNMax(int countryID, List<HarvestYearPlanResponse> cropTypeList)
    {
        var cropGroups = (countryID == (int)NMP.Commons.Enums.FarmCountry.Scotland) ? GetNmaxReportCropGroupsForScotland() : GetNmaxReportCropGroups();
        List<CropTypeResponse> cropTypes = await _fieldLogic.FetchAllCropTypes();
        // Add Winter Oilseed Rape - autumn nitrogen
        if (cropTypeList.Any(x => x.CropTypeID == (int)NMP.Commons.Enums.CropTypes.WinterOilseedRape))
        {
            bool isAutumn = false;
            (cropTypeList, isAutumn) = await HandleWinterOilseedRapeAutumnSpringCropType(cropTypeList, isAutumn);
            cropTypes = await AddAutumnInCropType(cropTypes, isAutumn);
        }

        var cropTypeMap = cropTypes.ToDictionary(c => c.CropTypeId, c => c.CropType);

        if (countryID == (int)NMP.Commons.Enums.FarmCountry.England || countryID == (int)NMP.Commons.Enums.FarmCountry.Scotland)
        {
            SetVegetableHints(cropGroups, cropTypeMap);
        }
        if (countryID == (int)NMP.Commons.Enums.FarmCountry.Wales)
        {
            RemoveVegetableGroups(cropGroups);
            var lettuceGroups = GetNmaxReportLettuceGroups();
            foreach (var group in lettuceGroups)
            {
                cropGroups[group.Key] = group.Value;
            }
            SetLettuceHint(cropGroups, cropTypeMap);
        }

        List<SelectListItem> list = await SelectListCropGroupData(cropGroups, cropTypeList);

        if (countryID == (int)NMP.Commons.Enums.FarmCountry.Scotland)
        {
            //To show winter oilseed rape autumn and spring as one crop 
            list = MergeWinterOilseedRapeAutumnSpring(list);
        }

        // Final sorted distinct list
        ViewBag.CropTypeList = list
            .DistinctBy(x => x.Value)   // avoid duplicates by ID
            .OrderBy(x => x.Text)
            .ToList();
    }
    // Autumn and spring Winter oilseed rape are shown as one option on the selection page;
    // the NMax report itself still lists them separately (see ExpandWinterOilseedRapeSelection).
    private static List<SelectListItem> MergeWinterOilseedRapeAutumnSpring(List<SelectListItem> list)
    {
        string springId = ((int)NMP.Commons.Enums.CropTypes.WinterOilseedRape).ToString();
        string autumnId = (-(int)NMP.Commons.Enums.CropTypes.WinterOilseedRape).ToString();

        var rapeItems = list.Where(x => x.Value == springId || x.Value == autumnId).ToList();
        if (rapeItems.Count == 0)
        {
            return list;
        }

        list.RemoveAll(x => rapeItems.Contains(x));
        list.Add(new SelectListItem
        {
            Value = rapeItems.Any(x => x.Value == springId) ? springId : autumnId,
            Text = Resource.lblWinterOilseedRape
        });
        return list;
    }

    // Checks every Winter oilseed rape crop (all fields); a crop without applications counts as spring.
    private async Task<(bool hasAutumn, bool hasSpring, HarvestYearPlanResponse? autumnCrop)> WinterOilseedRapeAutumnSpringForAllCrops(List<HarvestYearPlanResponse> plans)
    {
        bool hasAutumn = false;
        bool hasSpring = false;
        HarvestYearPlanResponse? autumnCrop = null;
        foreach (var crop in plans.Where(x => x.CropTypeID == (int)NMP.Commons.Enums.CropTypes.WinterOilseedRape))
        {
            WinterOilseedAutumnSpring check = await WinterOilseedRapeAutumnSpringCheck(crop.Year, crop.CropID);
            if (check.IsAutumnOnly || check.IsAutumnSpringBoth)
            {
                hasAutumn = true;
                autumnCrop ??= crop;
            }
            hasSpring |= !check.IsAutumnOnly || check.IsAutumnSpringBoth;
        }
        return (hasAutumn, hasSpring, autumnCrop);
    }

    private async Task ExpandWinterOilseedRapeSelection(ReportViewModel model)
    {
        string springId = ((int)NMP.Commons.Enums.CropTypes.WinterOilseedRape).ToString();
        string autumnId = (-(int)NMP.Commons.Enums.CropTypes.WinterOilseedRape).ToString();

        if (model.CropTypeList == null || !model.CropTypeList.Any(x => x == springId || x == autumnId))
        {
            return;
        }

        (List<HarvestYearPlanResponse> plans, Error? error) = await _cropLogic.FetchHarvestYearPlansByFarmId(model.Year.Value, model.FarmId.Value);
        if (!string.IsNullOrWhiteSpace(error?.Message) || plans == null)
        {
            return;
        }

        (bool hasAutumn, bool hasSpring, _) = await WinterOilseedRapeAutumnSpringForAllCrops(plans);

        model.CropTypeList.RemoveAll(x => x == springId || x == autumnId);
        if (hasSpring)
        {
            model.CropTypeList.Add(springId);
        }
        if (hasAutumn)
        {
            model.CropTypeList.Add(autumnId);
        }
    }

    private static async Task<List<SelectListItem>> SelectListCropGroupData(Dictionary<string, int[]> cropGroups, List<HarvestYearPlanResponse> cropTypeList)
    {
        var list = new List<SelectListItem>();
        foreach (var group in cropGroups)
        {
            // Find which IDs from this group exist in cropTypeList
            var available = cropTypeList
                .Where(c => group.Value.Contains(c.CropTypeID))
                .Select(c => c.CropTypeID)
                .ToList();

            if (available.Count == 0)
            {
                continue;
            }
            // Pick the first matching ID according to the defined group order
            int chosenId = group.Value.First(id => available.Contains(id));

            list.Add(new SelectListItem
            {
                Value = chosenId.ToString(),
                Text = group.Key
            });
        }

        // Handle crops not in groups
        var groupedIds = cropGroups.Values.SelectMany(g => g).ToHashSet();

        var remainingCrops = cropTypeList
            .Where(c => !groupedIds.Contains(c.CropTypeID))
            .Select(c => new SelectListItem
            {
                Value = c.CropTypeID.ToString(),
                Text = c.CropTypeName
            });

        list.AddRange(remainingCrops);
        return list;
    }
    private static async Task<List<CropTypeResponse>> AddAutumnInCropType(List<CropTypeResponse> cropTypes, bool isAutumn)
    {
        if (isAutumn)
        {
            cropTypes.Add(new CropTypeResponse
            {
                CropTypeId = -(int)NMP.Commons.Enums.CropTypes.WinterOilseedRape,
                CropType = Resource.lblWinterOilseedRape,
                CropGroupId = 1,
                CountryId = 3
            });
        }
        return cropTypes;
    }
    private async Task<(List<HarvestYearPlanResponse>, bool)> HandleWinterOilseedRapeAutumnSpringCropType(List<HarvestYearPlanResponse> cropTypeList, bool isAutumn)
    {
        (bool hasAutumn, bool hasSpring, HarvestYearPlanResponse? autumnCrop) = await WinterOilseedRapeAutumnSpringForAllCrops(cropTypeList);
        if (hasAutumn && autumnCrop != null)
        {
            isAutumn = true;
            // clone the crop that actually has the autumn application, not just the first one
            var copy = JsonConvert.DeserializeObject<HarvestYearPlanResponse>(JsonConvert.SerializeObject(autumnCrop));
            copy.CropTypeID = -(int)NMP.Commons.Enums.CropTypes.WinterOilseedRape;
            cropTypeList.Add(copy);
        }
        if (!hasSpring)
        {
            cropTypeList.RemoveAll(x => x.CropTypeID == (int)NMP.Commons.Enums.CropTypes.WinterOilseedRape);
        }
        return (cropTypeList, isAutumn);
    }
    private async Task<List<HarvestYearPlanResponse>> AddOrRemoveCropTypeItems(int countryID, List<HarvestYearPlanResponse> cropTypeList, Error? error)
    {
        if (countryID != (int)NMP.Commons.Enums.FarmCountry.Scotland)
        {
            cropTypeList = await AddOrRemoveCropTypeItemsForEngAndWales(countryID, cropTypeList, error);
        }
        else
        {
            cropTypeList = await AddOrRemoveCropTypeItemsForScotland(cropTypeList);
        }
        return cropTypeList;
    }

    private async Task<List<HarvestYearPlanResponse>> AddOrRemoveCropTypeItemsForScotland(List<HarvestYearPlanResponse> cropTypeList)
    {
        RemoveCropsForScotland(cropTypeList);
        //fetch data from ScotlandNMaxValues
        (List<ScotlandNMaxValue>? scotlandNMaxValue, _) = await _scotlandNMaxValueLogic.FetchAllScotlandNMaxValue();
        if (scotlandNMaxValue != null && scotlandNMaxValue.Count > 0)
        {
            List<HarvestYearPlanResponse> cropForNmaxReport = cropTypeList;

            return await FilterCropTypeList(cropForNmaxReport, cropTypeList, scotlandNMaxValue);

        }
        return cropTypeList;
    }

    private async Task<List<HarvestYearPlanResponse>> FilterCropTypeList(List<HarvestYearPlanResponse> cropForNmaxReport, List<HarvestYearPlanResponse> cropTypeList, List<ScotlandNMaxValue> scotlandNMaxValue)
    {
        var filtered = new List<HarvestYearPlanResponse>();

        foreach (var crop in cropForNmaxReport)
        {
            var hasNmaxCrop = scotlandNMaxValue.Any(x => x.CropTypeID == crop.CropTypeID);
            var (mpList, _) = await _cropLogic.FetchManagementperiodByCropId(crop.CropID, true);

            var mpId = mpList.FirstOrDefault()?.ID;
            if (mpId is null) continue;

            var (rec, _) = await _cropLogic.FetchRecommendationByManagementPeriodId(mpId.Value);

            if (rec != null &&
                (hasNmaxCrop ? (rec.NIndex != null && Convert.ToInt32(rec.NIndex) is > 0) : rec.FertilizerN is > 0))
            {
                filtered.Add(crop);
            }
        }

        return cropTypeList.Except(cropForNmaxReport.Except(filtered)).ToList();


    }

    private async Task<List<HarvestYearPlanResponse>> AddOrRemoveCropTypeItemsForEngAndWales(int countryID, List<HarvestYearPlanResponse> cropTypeList, Error? error)
    {
        (List<CropTypeLinkingResponse> cropTypeLinking, error) = await _cropLogic.FetchCropTypeLinking();
        if ((error == null || string.IsNullOrWhiteSpace(error.Message)) && cropTypeLinking != null && cropTypeLinking.Count > 0)
        {
            if (countryID == (int)NMP.Commons.Enums.FarmCountry.England)
            {
                cropTypeLinking = cropTypeLinking.Where(x => x.NMaxLimitEngland != null).ToList();
            }
            else if (countryID == (int)NMP.Commons.Enums.FarmCountry.Wales)
            {
                cropTypeLinking = cropTypeLinking.Where(x => x.NMaxLimitWales != null).ToList();
            }
            cropTypeList = cropTypeList
            .Where(crop => cropTypeLinking.
            Any(link => link.CropTypeId == crop.CropTypeID)
            && (crop.CropTypeID != (int)NMP.Commons.Enums.CropTypes.Grass
                 || crop.SwardTypeID == (int)NMP.Commons.Enums.SwardType.Grass)
            )
            .DistinctBy(x => x.CropTypeID)
            .ToList();
        }
        return cropTypeList;
    }
    [HttpGet]
    public async Task<IActionResult> CropAndFieldManagement(Guid? sessionId)
    {
        ReportViewModel? model = GetReportDataFromSession(sessionId);

        if (model == null)
        {
            return RedirectToAction(_farmListAction, "Farm", new { sessionId = sessionId });
        }
        BindNMPTFarmIdAndNameForNavigation(model);

        Error? error = null;
        string fieldIds = string.Join(",", model.FieldList);

        List<WarningHeaderResponse> warningHeaderResponses = await _warningLogic.FetchWarningHeaderByFieldIdAndYearAsync(fieldIds, model.Year.Value);
        ViewBag.WarningHeaders = warningHeaderResponses;

        (CropAndFieldReportResponse? cropAndFieldReportResponse, error) = await _fieldLogic.FetchCropAndFieldReportById(fieldIds, model.Year.Value);
        if (!string.IsNullOrWhiteSpace(error?.Message))
        {
            TempData[_errorOnSelectField] = error.Message;
            return RedirectToAction(_exportFieldsOrCropTypeAction, new { sessionId = sessionId });
        }

        model.CropAndFieldReport = cropAndFieldReportResponse;


        (List<NutrientResponseWrapper> nutrients, _) = await _fieldLogic.FetchNutrientsAsync();
        model.Nutrients = new List<NutrientResponseWrapper>();
        model.Nutrients = nutrients;



        if (model.CropAndFieldReport != null && model.CropAndFieldReport.Farm != null && model.FarmId != null)
        {
            model.FarmRB209CountryID = model.CropAndFieldReport.Farm.RB209CountryID;
            await BindExcessRainfallDataForCropFieldReport(model);
            BindCPHAndBussinessNameForCropAndFieldReport(model);
            model.CropAndFieldReport.Farm.FullAddress = string.Format("{0}, {1} {2}, {3}, {4}", model.CropAndFieldReport.Farm.Address1, model.CropAndFieldReport.Farm.Address2 != null ? model.CropAndFieldReport.Farm.Address2 + "," : string.Empty, model.CropAndFieldReport.Farm.Address3, model.CropAndFieldReport.Farm.Address4, model.CropAndFieldReport.Farm.Postcode);

            BindFullAddressforCropFieldReport(model);
            if (model.CropAndFieldReport.Farm.Fields?.Count > 0)
            {
                (bool flowControl, IActionResult value) = await BindDataForCropFieldReport(model);
                if (!flowControl)
                {
                    return value;
                }
            }
        }

        _logger.LogTrace("Report Controller : CropAndFieldManagement() post action called");
        return View(model);
    }

    private async Task<(bool flowControl, IActionResult value)> BindDataForCropFieldReport(ReportViewModel model)
    {
        int totalCount = 0;
        model.CropAndFieldReport.Farm.Fields = model.CropAndFieldReport.Farm.Fields.OrderBy(a => a.Name).ToList();
        decimal totalFarmArea = 0;

        int totalGrassArea = 0;
        int totalArableArea = 0;
        foreach (var fieldData in model.CropAndFieldReport.Farm.Fields)
        {
            List<int> fieldIdsForGrowthClass = new List<int>();
            fieldIdsForGrowthClass.Add(fieldData.ID.Value);

            totalFarmArea += fieldData.TotalArea.Value;
            if (fieldData.Crops != null && fieldData.Crops.Count > 0)
            {

                foreach (var cropData in fieldData.Crops)
                {
                    (bool flowControl, IActionResult value, totalCount, totalGrassArea, totalArableArea) = await BindGrassDataForCropFieldReport(totalCount, totalGrassArea, totalArableArea, fieldData, fieldIdsForGrowthClass, cropData, model);
                    if (!flowControl)
                    {
                        return (flowControl: false, value: value);
                    }
                    BindManagementDataForCropFieldReport(model, cropData);
                }
            }
            if (fieldData.SoilAnalysis != null)
            {
                BindSoilAnalysisDataForCropFieldReport(fieldData);
            }
        }
        model.CropAndFieldReport.Farm.GrassArea = totalGrassArea;
        model.CropAndFieldReport.Farm.ArableArea = totalArableArea;
        model.CropAndFieldReport.Farm.TotalFarmArea = totalFarmArea;
        ViewBag.TotalCount = totalCount;
        return (flowControl: true, value: null);
    }

    private async Task<(bool flowControl, IActionResult? value, int, int, int)> BindGrassDataForCropFieldReport(int totalCount, int totalGrassArea, int totalArableArea, FieldAndCropReportResponse fieldData, List<int> fieldIdsForGrowthClass, CropReportResponse cropData, ReportViewModel model)
    {
        if (cropData.CropTypeID == (int)NMP.Commons.Enums.CropTypes.Grass)
        {
            (bool flowControl, IActionResult? value) = await BindGrowthClassForCropAndFieldReport(fieldIdsForGrowthClass, cropData, model.FarmRB209CountryID.Value, model.SessionId);
            if (!flowControl && value != null)
            {
                return (flowControl: false, value: value, totalCount, totalGrassArea, totalArableArea);
            }

            totalCount++;
            if (cropData.CropOrder == 1)
            {
                BindEstablishmentNameForCropFieldReport(cropData);

                BindTotalAreaForCropAndFieldReport(ref totalGrassArea, ref totalArableArea, fieldData, cropData);
            }
            string defolicationName = string.Empty;
            defolicationName = await BindDefoliationSequenceForCropFieldReport(cropData, defolicationName);
            int defIndex = 0;
            var defolicationParts = (!string.IsNullOrWhiteSpace(defolicationName)) ? defolicationName.Split(',') : null;
            BindDefoliationSequenceNameForCropFieldReport(cropData, defIndex, defolicationParts);
        }

        return (flowControl: true, value: null, totalCount, totalGrassArea, totalArableArea);
    }

    private async Task BindManagementDataForCropFieldReport(ReportViewModel model, CropReportResponse cropData)
    {
        if (cropData.ManagementPeriods != null)
        {
            foreach (var manData in cropData.ManagementPeriods)
            {
                BindKIndexForCropFieldReport(manData);
                foreach (var organic in manData.OrganicManures)
                {
                    await BindRateUnitForCropFieldReport(model, organic);
                }
            }
        }
    }

    private static void BindFullAddressforCropFieldReport(ReportViewModel model)
    {
        if ((!string.IsNullOrWhiteSpace(model.CropAndFieldReport.Farm.FullAddress)) && model.CropAndFieldReport.Farm.CountryID != null)
        {
            model.CropAndFieldReport.Farm.FullAddress += ", " + Enum.GetName(typeof(NMP.Commons.Enums.FarmCountry), model.CropAndFieldReport.Farm.CountryID);
        }
    }

    private async Task BindExcessRainfallDataForCropFieldReport(ReportViewModel model)
    {
        (ExcessRainfalls excessRainfalls, _) = await _farmLogic.FetchExcessRainfallsAsync(model.FarmId.Value, model.Year.Value);
        if (excessRainfalls != null)
        {
            if (model.FarmRB209CountryID != (int)NMP.Commons.Enums.RB209Country.Scotland)
            {
                await BindExcessWinterRainfallForCropAndFieldReport(model, excessRainfalls);
            }
            else
            {
                BindWinterRainfallForCropAndFieldReport(model, excessRainfalls);
            }
        }
    }

    private static void BindSoilAnalysisDataForCropFieldReport(FieldAndCropReportResponse fieldData)
    {
        foreach (var soilAnalysis in fieldData.SoilAnalysis
    .Where(x => x != null && !string.IsNullOrWhiteSpace(x.PotassiumIndex)))
        {
            string? potassiumIndex = soilAnalysis.PotassiumIndex;
            string? updatedPotassiumIndex = null;

            updatedPotassiumIndex = BindUpdatedPotassiumIndexForReport(potassiumIndex, updatedPotassiumIndex);

            soilAnalysis.PotassiumIndex = updatedPotassiumIndex;


        }


    }

    private static string? BindUpdatedPotassiumIndexForReport(string potassiumIndex, string? updatedPotassiumIndex)
    {
        if (!string.IsNullOrWhiteSpace(potassiumIndex))
        {
            if (potassiumIndex == Resource.lblMinusTwo)
            {
                updatedPotassiumIndex = Resource.lblTwoMinus;
            }
            else if (potassiumIndex == Resource.lblPlusTwo)
            {
                updatedPotassiumIndex = Resource.lblTwoPlus;
            }
            else
            {
                updatedPotassiumIndex = potassiumIndex;
            }
        }

        return updatedPotassiumIndex;
    }

    private async Task BindRateUnitForCropFieldReport(ReportViewModel model, OrganicManureDataViewModel organic)
    {
        (ManureType? manureType, _) = await _mannerLogic.FetchManureTypeByManureTypeId(organic.ManureTypeID);

        if (model.FarmRB209CountryID == (int)NMP.Commons.Enums.RB209Country.Scotland)
        {
            organic.RateUnit = manureType.IsLiquid.Value ? Resource.lblCubicMeters : Resource.lbltonnes;
        }
        else
        {
            organic.RateUnit = manureType.IsLiquid.Value ? string.Format(_stringFormat, Resource.lblCubicMeters, Resource.lblPerHectare) : string.Format(_stringFormat, Resource.lbltonnes, Resource.lblPerHectare);
        }
    }

    private static void BindKIndexForCropFieldReport(RecommendationReportResponse manData)
    {
        if (manData.Recommendation != null)
        {
            manData.Recommendation.LimeIndex = manData.Recommendation.PH;
            manData.Recommendation.CropLime = (manData.Recommendation.PreviousAppliedLime != null && manData.Recommendation.PreviousAppliedLime > 0) ? manData.Recommendation.PreviousAppliedLime : manData.Recommendation.CropLime;
            if (manData.Recommendation.KIndex != null)
            {
                if (manData.Recommendation.KIndex == Resource.lblMinusTwo)
                {
                    manData.Recommendation.KIndex = Resource.lblTwoMinus;
                }
                else if (manData.Recommendation.KIndex == Resource.lblPlusTwo)
                {
                    manData.Recommendation.KIndex = Resource.lblTwoPlus;
                }
            }
        }
    }

    private static void BindDefoliationSequenceNameForCropFieldReport(CropReportResponse cropData, int defIndex, string[]? defolicationParts)
    {
        foreach (var manData in cropData.ManagementPeriods)
        {
            string part = (defolicationParts != null && defIndex < defolicationParts.Length) ? defolicationParts[defIndex].Trim() : string.Empty;
            string defoliationSequenceName = (!string.IsNullOrWhiteSpace(part)) ? char.ToUpper(part[0]).ToString() + part.Substring(1) : string.Empty;
            if (defolicationParts != null)
            {
                manData.DefoliationSequenceName = defoliationSequenceName;
            }
            defIndex++;
        }
    }

    private async Task<string> BindDefoliationSequenceForCropFieldReport(CropReportResponse cropData, string defolicationName)
    {
        if (cropData.SwardTypeID != null && cropData.PotentialCut != null && cropData.DefoliationSequenceID != null && string.IsNullOrWhiteSpace(defolicationName) && cropData.CropTypeID == (int)NMP.Commons.Enums.CropTypes.Grass)
        {

            (DefoliationSequenceResponse defResponse, Error grassError) = await _cropLogic.FetchDefoliationSequencesById(cropData.DefoliationSequenceID.Value);
            if (grassError == null && defResponse != null)
            {
                defolicationName = defResponse.DefoliationSequenceDescription;
                if (!string.IsNullOrWhiteSpace(defolicationName))
                {
                    List<string> defoliationList = defolicationName
                    .Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(s => s.Trim())
                    .ToList();

                    cropData.DefoliationSequenceName = CommonHelpers.ShorthandDefoliationSequence(defoliationList);
                }
            }

        }

        return defolicationName;
    }

    private static void BindTotalAreaForCropAndFieldReport(ref int totalGrassArea, ref int totalArableArea, FieldAndCropReportResponse fieldData, CropReportResponse cropData)
    {
        if (cropData.CropTypeID == (int)NMP.Commons.Enums.CropTypes.Grass)
        {
            totalGrassArea += (int)Math.Round(fieldData.TotalArea.Value);
        }
        else
        {
            totalArableArea += (int)Math.Round(fieldData.TotalArea.Value);
        }
    }

    private static void BindEstablishmentNameForCropFieldReport(CropReportResponse cropData)
    {
        if (cropData.Establishment != null)
        {
            if (cropData.Establishment != (int)NMP.Commons.Enums.Season.Autumn &&
            cropData.Establishment != (int)NMP.Commons.Enums.Season.Spring)
            {
                cropData.EstablishmentName = Resource.lblExistingSwards;
            }
            else if (cropData.Establishment == (int)NMP.Commons.Enums.Season.Spring)
            {
                cropData.EstablishmentName = Resource.lblSpringSown;
            }
        }
    }

    private async Task<(bool flowControl, IActionResult? value)> BindGrowthClassForCropAndFieldReport(List<int> fieldIdsForGrowthClass, CropReportResponse cropData, int rb209CountryId,Guid? sessionId)
    {
        Error? error = null;
        if (rb209CountryId == (int)NMP.Commons.Enums.RB209Country.Scotland)
        {
            (List<GrassSiteClassResponse> grassSiteClasses, error) = await _cropLogic.FetchGrassSiteClass(fieldIdsForGrowthClass);
            if (!string.IsNullOrWhiteSpace(error?.Message))
            {
                TempData[_errorOnSelectField] = error.Message;
                return (flowControl: false, value: RedirectToAction(_exportFieldsOrCropTypeAction, new { sessionId = sessionId }));
            }

            if (cropData.SwardTypeID != (int)NMP.Commons.Enums.SwardType.RedClover)
            {
                cropData.SiteClass = grassSiteClasses.FirstOrDefault()?.SiteClass;
            }
        }
        else
        {
            (List<GrassGrowthClassResponse> grassGrowthClasses, error) = await _cropLogic.FetchGrassGrowthClass(fieldIdsForGrowthClass);
            if (!string.IsNullOrWhiteSpace(error?.Message))
            {
                TempData[_errorOnSelectField] = error.Message;
                return (flowControl: false, value: RedirectToAction(_exportFieldsOrCropTypeAction, new { sessionId = sessionId }));
            }

            if (cropData.SwardTypeID == (int)NMP.Commons.Enums.SwardType.Grass)
            {
                cropData.GrowthClass = grassGrowthClasses.FirstOrDefault()?.GrassGrowthClassName;
            }
        }

        return (flowControl: true, value: null);
    }

    private static void BindCPHAndBussinessNameForCropAndFieldReport(ReportViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.CropAndFieldReport?.Farm.CPH))
        {
            model.CropAndFieldReport.Farm.CPH = Resource.lblNotEntered;
        }
        if (string.IsNullOrWhiteSpace(model.CropAndFieldReport?.Farm.BusinessName))
        {
            model.CropAndFieldReport.Farm.BusinessName = Resource.lblNotEntered;
        }
    }

    private static void BindWinterRainfallForCropAndFieldReport(ReportViewModel model, ExcessRainfalls excessRainfalls)
    {
        if (excessRainfalls.WinterRainfall == 500)
        {
            model.CropAndFieldReport.WinterRainfall = Resource.lbl450OrMore;
        }
        else
        {
            model.CropAndFieldReport.WinterRainfall = Resource.lblLessThan450;
        }
    }

    private async Task BindExcessWinterRainfallForCropAndFieldReport(ReportViewModel model, ExcessRainfalls excessRainfalls)
    {
        (List<CommonResponse> excessWinterRainfallOption, _) = await _farmLogic.FetchExcessWinterRainfallOptionAsync();
        if (excessWinterRainfallOption != null && excessWinterRainfallOption.Count > 0)
        {
            string? excessRainfallName = excessWinterRainfallOption.FirstOrDefault(x => x.Value == excessRainfalls.WinterRainfall)?.Name;
            if (!string.IsNullOrWhiteSpace(excessRainfallName))
            {
                string[] parts = excessRainfallName.Split(new string[] { " - " }, StringSplitOptions.None);
                model.CropAndFieldReport.ExcessWinterRainfall = $"{parts[0]} ({parts[1]})";
            }

        }

    }

    public async Task<IActionResult> ReportType(string i, string? j, Guid? sessionId)
    {
        _logger.LogTrace("Report Controller : ReportType() action called");
        ReportViewModel? model = GetReportDataFromSession(sessionId);
        if (model == null)
        {
            _logger.LogTrace("Report Controller : ReportType() action : ReportViewModel is null in session");
            return RedirectToAction(_farmListAction, "Farm", new { sessionId = sessionId });
        }
        try
        {
            if (string.IsNullOrWhiteSpace(i) && string.IsNullOrWhiteSpace(j))
            {
                return RedirectToAction(_farmListAction, "Farm", new { sessionId = sessionId });
            }

            if (!(string.IsNullOrWhiteSpace(i) && string.IsNullOrWhiteSpace(j)))
            {

                model.EncryptedFarmId = i;
                model.EncryptedHarvestYear = j;
                model.FarmId = Convert.ToInt32(_farmDataProtector.Unprotect(model.EncryptedFarmId.ToString()));
                model.Year = Convert.ToInt32(_farmDataProtector.Unprotect(model.EncryptedHarvestYear.ToString()));
                (FarmResponse? farm, _) = await _farmLogic.FetchFarmByIdAsync(model.FarmId.Value);
                if (farm != null)
                {
                    model.FarmName = farm.Name;
                }
            }
            BindNMPTFarmIdAndNameForNavigation(model);

        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in ReportType() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["ErrorOnHarvestYearOverview"] = ex.Message;
            return RedirectToAction("HarvestYearOverview", new
            {
                id = model.EncryptedFarmId,
                year = model.EncryptedHarvestYear,
                sessionId = sessionId
            });
        }
        return View(model);
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ReportType(ReportViewModel model)
    {
        _logger.LogTrace("Report Controller : ReportType() post action called");
        try
        {
            if (model.ReportType == null)
            {
                ModelState.AddModelError("ReportType", Resource.MsgSelectTheFarmInformationAndPlanningReportYouWantToCreate);
            }
            BindNMPTFarmIdAndNameForNavigation(model);
            if (!ModelState.IsValid)
            {
                return View("ReportType", model);
            }

            SetReportDataToSession(model);

            if (model.Year != null)
            {
                return RedirectToAction(_exportFieldsOrCropTypeAction, new { sessionId = model.SessionId });
            }
            else
            {
                return RedirectToAction("Year", new { sessionId = model.SessionId });
            }
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in ReportType() post action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["ErrorOnReportSelection"] = ex.Message;
            return View(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> NMaxReport(Guid? sessionId)
    {
        _logger.LogTrace("Report Controller : NMaxReport() action called");
        ReportViewModel? model = GetReportDataFromSession(sessionId);
        try
        {
            if (model == null)
            {
                return RedirectToAction(_farmListAction, "Farm", new { sessionId = sessionId });
            }
            BindNMPTFarmIdAndNameForNavigation(model);

            model.NMaxLimitReport = new List<NMaxReportResponse>();
            Error? error = null;
            (model.Farm, error) = await _farmLogic.FetchFarmByIdAsync(model.FarmId.Value);
            if (!string.IsNullOrWhiteSpace(error?.Message))
            {
                TempData[_errorOnSelectField] = error.Message;
                return RedirectToAction(_exportFieldsOrCropTypeAction, new { sessionId = model.SessionId });
            }
            model.FarmRB209CountryID = model.Farm.RB209CountryID;            
            (List<HarvestYearPlanResponse> harvestYearPlanResponse, error) = await _cropLogic.FetchHarvestYearPlansByFarmId(model.Year.Value, model.FarmId.Value);
            if (harvestYearPlanResponse.Count > 0)
            {
                // Get your dictionary of groups
                Dictionary<string, int[]> cropGroups = BindCropGroupsForNmaxReport(model);
                // Build reverse lookup: cropId -> groupIds[]
                var idToGroup = cropGroups
                    .SelectMany(g => g.Value, (g, id) => new { id, groupIds = g.Value })
                    .ToDictionary(x => x.id, x => x.groupIds);

                var cropGroupIds = model.CropTypeList?
                .Select(cropType => int.Parse(cropType)).ToList();

                // Winter oilseed rape autumn (negative id) must be rendered before spring
                WinterOilseedRapeAutmnSpringOrder(cropGroupIds);

                List<CropTypeResponse> cropTypes = await _fieldLogic.FetchAllCropTypes();
                if (cropGroupIds != null)
                {
                    foreach (int cropGroup in cropGroupIds)
                    {
                        (bool flowControl, IActionResult value) = await BindNMaxLimitReportData(model, error, harvestYearPlanResponse, cropGroups, idToGroup, cropTypes, cropGroup);
                        if (!flowControl)
                        {
                            return value;
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in NMaxReport() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData[_errorOnSelectField] = ex.Message;
            return RedirectToAction(_exportFieldsOrCropTypeAction, new { sessionId = sessionId });
        }
        return View(model);
    }

    private static void WinterOilseedRapeAutmnSpringOrder(List<int>? cropGroupIds)
    {
        int autumnId = -(int)NMP.Commons.Enums.CropTypes.WinterOilseedRape;
        int springId = (int)NMP.Commons.Enums.CropTypes.WinterOilseedRape;
        if (cropGroupIds != null && cropGroupIds.Contains(autumnId) && cropGroupIds.Contains(springId))
        {
            cropGroupIds.Remove(autumnId);
            cropGroupIds.Insert(cropGroupIds.IndexOf(springId), autumnId);
        }
    }

    private async Task<(bool flowControl, IActionResult value)> BindNMaxLimitReportData(ReportViewModel model, Error? error, List<HarvestYearPlanResponse> harvestYearPlanResponse, Dictionary<string, int[]> cropGroups, Dictionary<int, int[]> idToGroup, List<CropTypeResponse> cropTypes, int cropGroup)
    {

        bool isAutumn = cropGroup == -(int)NMP.Commons.Enums.CropTypes.WinterOilseedRape;

        List<int> selectedCropGroupList = BindselectedCropGroupListForNmaxReport(idToGroup, cropGroup);
        string cropTypeName = string.Empty;
        int? nMaxLimit = 0;
        List<NitrogenApplicationsForNMaxReportResponse> nitrogenApplicationsForNMaxReportResponse = new List<NitrogenApplicationsForNMaxReportResponse>();
        List<NMaxLimitReportResponse> nMaxLimitReportResponse = new List<NMaxLimitReportResponse>();
        List<FieldDetails>? fieldDetail = null;
        string groupName = cropGroups
        .FirstOrDefault(group => group.Value.Contains(cropGroup)).Key;
        (groupName, List<ScotlandNMaxValue> scotlandNMaxValue) = await BindGroupNameAndScotalndNmaxValueForNmaxReport(model, cropTypes, cropGroup, groupName);

        (nitrogenApplicationsForNMaxReportResponse, nMaxLimitReportResponse, fieldDetail, nMaxLimit, error) = await GetNMaxReportData(harvestYearPlanResponse, model,
                       nitrogenApplicationsForNMaxReportResponse, nMaxLimitReportResponse, selectedCropGroupList, scotlandNMaxValue, isAutumn);
        cropTypeName = cropTypes.Where(x => x.CropTypeId == cropGroup).Select(x => x.CropType).FirstOrDefault();

        if (!string.IsNullOrWhiteSpace(error?.Message))
        {
            TempData[_errorOnSelectField] = error.Message;
            return (flowControl: false, value: RedirectToAction(_exportFieldsOrCropTypeAction, new { sessionId = model.SessionId }));
        }

        if (nMaxLimitReportResponse != null && nMaxLimitReportResponse.Count > 0)
        {
            bool isComply = BindIsComplyForNmaxReport(nitrogenApplicationsForNMaxReportResponse, nMaxLimitReportResponse);
            var fullReport = new NMaxReportResponse
            {
                CropTypeName = cropTypeName ?? string.Empty,
                NmaxLimit = nMaxLimit ?? 0,
                GroupName = groupName ?? string.Empty,
                IsComply = isComply,
                NMaxLimitReportResponse = nMaxLimitReportResponse,
                NitrogenApplicationsForNMaxReportResponse = (nitrogenApplicationsForNMaxReportResponse != null && nitrogenApplicationsForNMaxReportResponse.Count > 0) ? nitrogenApplicationsForNMaxReportResponse : null,
                FieldDetail = fieldDetail

            };
            model.NMaxLimitReport.Add(fullReport);
        }


        return (flowControl: true, value: null);
    }

    private static bool BindIsComplyForNmaxReport(List<NitrogenApplicationsForNMaxReportResponse> nitrogenApplicationsForNMaxReportResponse, List<NMaxLimitReportResponse> nMaxLimitReportResponse)
    {
        bool isComply = false;
        if (nMaxLimitReportResponse != null && nitrogenApplicationsForNMaxReportResponse != null)
        {
            isComply = nMaxLimitReportResponse.Sum(x => x.MaximumLimitForNApplied) >=
                nitrogenApplicationsForNMaxReportResponse.Sum(x => x.NTotal);
        }

        return isComply;
    }

    private static Dictionary<string, int[]> BindCropGroupsForNmaxReport(ReportViewModel model)
    {
        var cropGroups = (model.Farm.CountryID == (int)NMP.Commons.Enums.FarmCountry.Scotland) ? GetNmaxReportCropGroupsForScotland() : GetNmaxReportCropGroups();
        if (model.Farm.CountryID == (int)NMP.Commons.Enums.FarmCountry.Wales)
        {
            RemoveVegetableGroups(cropGroups);
            var lettuceGroups = GetNmaxReportLettuceGroups();
            foreach (var group in lettuceGroups)
            {
                cropGroups[group.Key] = group.Value;
            }
        }

        return cropGroups;
    }

    private static List<int> BindselectedCropGroupListForNmaxReport(Dictionary<int, int[]> idToGroup, int cropGroup)
    {
        List<int> selectedCropGroupList = idToGroup
       .Where(x => x.Key == cropGroup).SelectMany(x => x.Value).ToList();

        if (selectedCropGroupList.Count == 0)
        {
            selectedCropGroupList.Add(cropGroup);
        }

        return selectedCropGroupList;
    }

    private async Task<(string groupName, List<ScotlandNMaxValue> scotlandNMaxValue)> BindGroupNameAndScotalndNmaxValueForNmaxReport(ReportViewModel model, List<CropTypeResponse> cropTypes, int cropGroup, string groupName)
    {
        if (string.IsNullOrWhiteSpace(groupName))
        {
            groupName = cropTypes.Where(x => x.CropTypeId == cropGroup).Select(x => x.CropType).FirstOrDefault();
        }

        List<ScotlandNMaxValue>? scotlandNMaxValue = null;
        if (model.FarmRB209CountryID == (int)NMP.Commons.Enums.RB209Country.Scotland)
        {
            (scotlandNMaxValue, _) = await _scotlandNMaxValueLogic.FetchAllScotlandNMaxValue();
        }

        return (groupName, scotlandNMaxValue);
    }

    private async Task<(List<NitrogenApplicationsForNMaxReportResponse>, List<NMaxLimitReportResponse>, List<FieldDetails> fieldDetail, int nMaxLimit, Error?)> GetNMaxReportData(List<HarvestYearPlanResponse> harvestYearPlanResponse, ReportViewModel model,
        List<NitrogenApplicationsForNMaxReportResponse> nitrogenApplicationsForNMaxReportResponse, List<NMaxLimitReportResponse> nMaxLimitReportResponse, List<int> selectedCropGroupList, List<ScotlandNMaxValue>? scotlandNMaxValue, bool isAutumn)
    {
        List<HarvestYearPlanResponse> cropDetails = await UpdateCropDetailsForAutumnSpring(selectedCropGroupList, harvestYearPlanResponse);
        Error? error = null;
        int? nmaxLimit = 0;
        List<FieldDetails> fieldDetail = new List<FieldDetails>();

        (List<CropTypeLinkingResponse> cropTypeLinkingList, _) = await _organicManureLogic.FetchAllCropTypeLinking();

        foreach (var cropData in cropDetails)
        {
            if (model.FarmRB209CountryID == (int)NMP.Commons.Enums.RB209Country.Scotland)
            {
                nmaxLimit = await GetNMaxValueForScotland(error, cropData, isAutumn, scotlandNMaxValue);
            }
            else
            {
                nmaxLimit = FetchNmaxLimit(model.Farm.CountryID.Value, cropTypeLinkingList?.FirstOrDefault(x => x.CropTypeId == cropData.CropTypeID));
            }
            if (nmaxLimit != null)
            {
                (nitrogenApplicationsForNMaxReportResponse, nMaxLimitReportResponse, fieldDetail, nmaxLimit) = await BindNmaxReportData(nmaxLimit.Value, cropData, model, nitrogenApplicationsForNMaxReportResponse, nMaxLimitReportResponse, fieldDetail, scotlandNMaxValue, isAutumn);
            }
        }
        return (nitrogenApplicationsForNMaxReportResponse, nMaxLimitReportResponse, fieldDetail, nmaxLimit ?? 0, error);
    }
    private static async Task<List<HarvestYearPlanResponse>> UpdateCropDetailsForAutumnSpring(List<int> selectedCropGroupList, List<HarvestYearPlanResponse> harvestYearPlanResponse)
    {
        int winterOilseedRapeCropTypeId = (int)NMP.Commons.Enums.CropTypes.WinterOilseedRape;
        var normalizedCropGroupList = selectedCropGroupList.Select(x => x == -winterOilseedRapeCropTypeId ? winterOilseedRapeCropTypeId : x).ToList();

        List<HarvestYearPlanResponse> cropDetails = harvestYearPlanResponse.Where(x => normalizedCropGroupList.Contains(x.CropTypeID)).ToList();
        return cropDetails;
    }
    // ======================================
    // NMAX REPORT
    // ======================================
#pragma warning disable S107
    private async Task<(
        List<NitrogenApplicationsForNMaxReportResponse>,
        List<NMaxLimitReportResponse>,
        List<FieldDetails>,
        int)>
    BindNmaxReportData(
        int nmaxLimit,
        HarvestYearPlanResponse cropData,
        ReportViewModel model,
        List<NitrogenApplicationsForNMaxReportResponse> nitrogenList,
        List<NMaxLimitReportResponse> nMaxList,
        List<FieldDetails> fieldDetail,
        List<ScotlandNMaxValue>? scotlandNMaxValue, bool isAutumn)
    {
        (Crop? crop, _) = await _cropLogic.FetchCropById(cropData.CropID);
        var field = await _fieldLogic.FetchFieldByFieldId(crop.FieldID.Value);

        if (field?.IsWithinNVZ != true)
            return (nitrogenList, nMaxList, fieldDetail, nmaxLimit);

        string cropTypeName = cropData.CropTypeName;
        int nMaxLimitForCropType = nmaxLimit;

        string previousCrop =
            await _reportLogic.GetPreviousCropAsync(field.ID.Value, model.Year.Value);

        bool isScotland = IsScotland(model);

        if (!isScotland)
        {
            await _reportLogic.ProcessEnglandAndWales(
                crop,
                field,
                model,
                cropData,
                 cropTypeName,
                 nMaxLimitForCropType,
                nMaxList);
        }
        else
        {
            var context = new ProcessScotlandContext
            {
                Model = model,
                CropData = cropData,
                FieldDetails = fieldDetail,
                NMaxLimitForCropType = nMaxLimitForCropType,
                NMaxList = nMaxList,
                PreviousCrop = previousCrop,
                ScotlandNMaxValues = scotlandNMaxValue,
                IsAutumn = isAutumn
            };

            await _reportLogic.ProcessScotland(context);
        }

        await AddNitrogenResponse(
            crop,
            field,
            cropTypeName,
            nitrogenList, isAutumn);

        return (nitrogenList, nMaxList, fieldDetail, nmaxLimit);
    }
#pragma warning restore S107

    // ======================================
    // ENGLAND & WALES
    // ======================================






    // ======================================
    // NITROGEN RESPONSE
    // ======================================
    private async Task AddNitrogenResponse(
        Crop crop,
        Field field,
        string cropTypeName,
        List<NitrogenApplicationsForNMaxReportResponse> nitrogenList, bool isAutumn)
    {
        decimal? fertiliserN = null;
        decimal? organicN = null;

        var (manList, _) =
            await _cropLogic.FetchManagementperiodByCropId(crop.ID.Value, false);

        if (manList?.Any() == true)
            (fertiliserN, organicN) =
                await _reportLogic.FetchTotalNitroegen(manList, isAutumn);

        nitrogenList.Add(new NitrogenApplicationsForNMaxReportResponse
        {
            FieldId = field.ID.Value,
            FieldName = field.Name ?? "",
            CropTypeName = cropTypeName,
            CropArea = field.CroppedArea ?? 0,

            InorganicNRate = fertiliserN != null ? (int)Math.Round(fertiliserN.Value, 0) : null,
            InorganicNTotal = fertiliserN != null ? (int)Math.Round(fertiliserN.Value * field.CroppedArea.Value, 0) : null,

            OrganicCropAvailableNRate = organicN != null ? (int)Math.Round(organicN.Value, 0) : null,
            OrganicCropAvailableNTotal = organicN != null ? (int)Math.Round(organicN.Value * field.CroppedArea.Value, 0) : null,

            NRate = (fertiliserN == null && organicN == null)
                ? null
                : (int)Math.Round((fertiliserN ?? 0) + (organicN ?? 0), 0),

            NTotal = (fertiliserN == null && organicN == null)
                ? null
                : (int)Math.Round(((fertiliserN ?? 0) + (organicN ?? 0)) * field.CroppedArea.Value, 0)
        });
    }





    private static decimal CalculateYield(decimal yield, decimal baseValue, decimal multiplier)
    {
        return yield > baseValue
            ? (int)Math.Round(((yield - baseValue) / 0.1m) * multiplier)
            : 0;
    }

    private async Task<int?> GetNMaxValueForScotland(Error? error, HarvestYearPlanResponse cropData, bool isAutumn, List<ScotlandNMaxValue>? scotlandNMaxValueList)
    {
        int? nMaxLimit = null;
        Recommendation? recommendation = null;
        (List<ManagementPeriod> managementPeriodList, _) = await _cropLogic.FetchManagementperiodByCropId(cropData.CropID, true);
        if (managementPeriodList.Count > 0)
        {
            int managementPeriodId = managementPeriodList[0].ID.Value;

            (recommendation, error) = await _cropLogic.FetchRecommendationByManagementPeriodId(managementPeriodId);
            if (recommendation == null)
            {
                return null;
            }
            if (cropData.CropTypeID == (int)NMP.Commons.Enums.CropTypes.Grass)
            {
                return await GetScotlandGrassNMax(cropData);
            }
            nMaxLimit = await CalculateNmax(recommendation, nMaxLimit, cropData, isAutumn, scotlandNMaxValueList);
        }

        return nMaxLimit;
    }

    private async Task<int?> GetScotlandGrassNMax(HarvestYearPlanResponse cropData)
    {
        (List<GrassSiteClassResponse> grassSiteClasses, _) = await _cropLogic.FetchGrassSiteClass(new List<int> { cropData.FieldID });
        int siteClass = grassSiteClasses?.FirstOrDefault()?.SiteClassId ?? 0;
        (int? grassNMax, _) = await _organicManureLogic.FetchScotlandGrassNmax(cropData.SwardTypeID ?? 0, cropData.SwardManagementID ?? 0, cropData.DefoliationSequenceID ?? 0, siteClass);
        return grassNMax;
    }
    private static async Task<int?> CalculateNmax(Recommendation recommendation, int? nMaxLimit, HarvestYearPlanResponse cropData, bool isAutumn, List<ScotlandNMaxValue>? scotlandNMaxValueList)
    {
        if (scotlandNMaxValueList != null && scotlandNMaxValueList.Count > 0 && scotlandNMaxValueList.Any(x => x.CropTypeID == cropData.CropTypeID))
        {
            ScotlandNMaxValue? scotlandNMaxValue = scotlandNMaxValueList.FirstOrDefault(x => x.CropTypeID == cropData.CropTypeID && x.SoilTypeID == (isAutumn ? -1 : cropData.SoilTypeID));

            string? nResidueGroup = recommendation?.NIndex;
            if (scotlandNMaxValue != null && int.TryParse(nResidueGroup, out int groupNo))
            {
                nMaxLimit = groupNo switch
                {
                    1 => scotlandNMaxValue.ResidueGroup1,
                    2 => scotlandNMaxValue.ResidueGroup2,
                    3 => scotlandNMaxValue.ResidueGroup3,
                    4 => scotlandNMaxValue.ResidueGroup4,
                    5 => scotlandNMaxValue.ResidueGroup5,
                    6 => scotlandNMaxValue.ResidueGroup6,
                    _ => null
                };

            }
        }
        else
        {
            decimal? appliedN = recommendation?.FertilizerN;
            if (appliedN != null)
            {
                nMaxLimit = (int)Math.Round(appliedN.Value, 0);
            }
        }
        return nMaxLimit;
    }



    [HttpGet]
    public async Task<IActionResult> ReportOptions(string f, string? h, string? r, Guid? sessionId)
    {
        _logger.LogTrace("Report Controller : ReportOptions() action called");
        ReportViewModel? model = GetReportDataFromSession(sessionId);

        try
        {
            if (model == null && string.IsNullOrWhiteSpace(f) && string.IsNullOrWhiteSpace(h))
            {
                return RedirectToAction(_farmListAction, "Farm", new { sessionId = sessionId });
            }

            if (model == null)
            {
                model = await GetFarmByEncryptedFarmId(f, h);
            }

            if (model.FarmId != null && model.Country == null)
            {
                (FarmResponse? farm, _) = await _farmLogic.FetchFarmByIdAsync(model.FarmId.Value);
                if (farm != null)
                {
                    model.FarmName = farm.Name;
                    model.Country = farm.CountryID;
                }
            }

            SetReportDataToSession(model);
            BindNMPTFarmIdAndNameForNavigation(model);

            if (!string.IsNullOrWhiteSpace(r))
            {
                model.IsManageImportExport = true;
                SetReportDataToSession(model);
            }
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in ReportType() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["ErrorOnHarvestYearOverview"] = ex.Message;
            return RedirectToAction("HarvestYearOverview", new
            {
                id = model?.EncryptedFarmId,
                year = model?.EncryptedHarvestYear,
                sessionId = sessionId
            });
        }
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReportOptions(ReportViewModel model)
    {
        _logger.LogTrace("Report Controller : ReportOptions() post action called");
        try
        {
            if (model.ReportOption == null)
            {
                ModelState.AddModelError("ReportOption", Resource.MsgSelectAnOptionBeforeContinuing);
            }
            BindNMPTFarmIdAndNameForNavigation(model);

            if (!ModelState.IsValid)
            {
                if (model.FarmId != null && model.Country == null)
                {
                    (FarmResponse? farm, _) = await _farmLogic.FetchFarmByIdAsync(model.FarmId.Value);
                    if (farm != null)
                    {
                        model.Country = farm.CountryID;
                    }
                }
                return View(model);
            }

            SetReportDataToSession(model);


            if (model.ReportOption == (int)NMP.Commons.Enums.ReportOption.FieldRecordsAndPlan)
            {
                model.NVZReportOption = null;
                model.FieldAndPlanReportOption = (int)NMP.Commons.Enums.FieldAndPlanReportOption.CropFieldManagementReport;
                SetReportDataToSession(model);

                if ((model.IsComingFromPlan.HasValue && model.IsComingFromPlan.Value))
                {
                    return RedirectToAction(_exportFieldsOrCropTypeAction, new { sessionId = model.SessionId });
                }
                else
                {
                    return RedirectToAction("Year", new { sessionId = model.SessionId });
                }
            }
            if (model.ReportOption == (int)NMP.Commons.Enums.ReportOption.FarmAndFieldDetailsForNVZRecord)
            {
                return RedirectToAction(_nVZComplianceReportsAction, new { sessionId = model.SessionId });
            }

            return View(model);
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in ReportOptions() post action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData[_errorOnReportOptions] = ex.Message;
            return View(model);
        }
    }

    [HttpGet]
    public IActionResult FieldAndPlanReports(Guid? sessionId)
    {
        _logger.LogTrace("Report Controller : FieldAndPlanReports() action called");
        ReportViewModel? model = GetReportDataFromSession(sessionId);
        try
        {
            if (model == null)
            {
                return RedirectToAction(_farmListAction, "Farm", new { sessionId = sessionId });
            }
            BindNMPTFarmIdAndNameForNavigation(model);
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in FieldAndPlanReports() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData[_errorOnReportOptions] = ex.Message;
            return RedirectToAction(_reportOptionsAction, new { sessionId = sessionId });
        }
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult FieldAndPlanReports(ReportViewModel model)
    {
        _logger.LogTrace("Report Controller : FieldAndPlanReports() post action called");
        try
        {
            if (model.FieldAndPlanReportOption == null)
            {
                ModelState.AddModelError("FieldAndPlanReportOption", Resource.MsgSelectTheFarmInformationAndPlanningReportYouWantToCreate);
            }
            BindNMPTFarmIdAndNameForNavigation(model);
            if (!ModelState.IsValid)
            {
                return View(model);
            }
            model.NVZReportOption = null;
            if (model.FieldAndPlanReportOption == (int)NMP.Commons.Enums.FieldAndPlanReportOption.CropFieldManagementReport)
            {

                SetReportDataToSession(model);

                if ((model.IsComingFromPlan.HasValue && model.IsComingFromPlan.Value))
                {
                    return RedirectToAction(_exportFieldsOrCropTypeAction, new { sessionId = model.SessionId });
                }
                else
                {
                    return RedirectToAction("Year", new { sessionId = model.SessionId });
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in FieldAndPlanReports() post action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["ErrorOnFieldAndPlanReports"] = ex.Message;
            return View(model);
        }
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> NVZComplianceReports(string? q, Guid? sessionId)//success Msg
    {
        _logger.LogTrace("Report Controller : NVZComplianceReports() action called");
        ReportViewModel? model = GetReportDataFromSession(sessionId);
        try
        {
            if (model == null)
            {
                return RedirectToAction(_farmListAction, "Farm", new { sessionId = sessionId });
            }

            if (model.FarmId != null && model.Country == null)
            {
                (FarmResponse? farm, _) = await _farmLogic.FetchFarmByIdAsync(model.FarmId.Value);
                if (farm != null)
                {
                    model.FarmName = farm.Name;
                    model.Country = farm.CountryID;
                }
                SetReportDataToSession(model);
            }
            BindNMPTFarmIdAndNameForNavigation(model);
            if (!string.IsNullOrWhiteSpace(q))
            {
                TempData[_tempDataForSuccessMsg] = _reportDataProtector.Unprotect(q);
            }
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in NVZComplianceReports() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData[_errorOnReportOptions] = ex.Message;
            return RedirectToAction(_reportOptionsAction, new { sessionId = sessionId });
        }
        return View(model);
    }
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> NVZComplianceReports(ReportViewModel model)
    {
        _logger.LogTrace("Report Controller : NVZComplianceReports() post action called");
        try
        {
            if (model.NVZReportOption == null)
            {
                ModelState.AddModelError("NVZReportOption", string.Format(Resource.MsgSelectTheReportYouWantToCreate, Resource.lblNVZComplianceReport));
            }
            BindNMPTFarmIdAndNameForNavigation(model);
            if (!ModelState.IsValid)
            {
                if (model.FarmId != null && model.Country == null)
                {
                    (FarmResponse? farm, _) = await _farmLogic.FetchFarmByIdAsync(model.FarmId.Value);

                    model.FarmName = farm?.Name;
                    model.Country = farm?.CountryID;

                    _reportLogic.SetReportDataToSession(model);
                }
                return View(model);
            }
            model.FieldAndPlanReportOption = null;
            model.IsCheckList = false;
            _reportLogic.SetReportDataToSession(model);
            (bool flowControl, IActionResult? value) = RedirectForNVZComplianceReports(model);
            if (!flowControl && value != null)
            {
                return value;
            }
            string? isComingFromPlan = (model.IsComingFromPlan.HasValue && model.IsComingFromPlan.Value) ? _reportDataProtector.Protect(model.IsComingFromPlan.ToString()) : string.Empty;
            if (model.NVZReportOption == (int)NMP.Commons.Enums.NvzReportOption.ExistingManureStorageCapacityReport)
            {
                _reportLogic.SetReportDataToSession(model);
                return RedirectToAction("ManageStorageCapacity", "StorageCapacity", new { y = model.EncryptedHarvestYear, q = model.EncryptedFarmId, isPlan = isComingFromPlan,sessionId=model.SessionId });
            }
            return View(model);
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in NVZComplianceReports() post action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["ErrorOnNVZComplianceReports"] = ex.Message;
            return View(model);
        }
    }

    private (bool flowControl, IActionResult? value) RedirectForNVZComplianceReports(ReportViewModel model)
    {
        if (model.NVZReportOption == (int)NMP.Commons.Enums.NvzReportOption.NmaxReport)
        {
            SetReportDataToSession(model);
            if ((model.IsComingFromPlan.HasValue && model.IsComingFromPlan.Value))
            {
                return (flowControl: false, value: RedirectToAction(_exportFieldsOrCropTypeAction, new { sessionId = model.SessionId }));
            }
            else
            {
                return (flowControl: false, value: RedirectToAction("Year", new { sessionId = model.SessionId }));
            }
        }
        if (model.NVZReportOption == (int)NMP.Commons.Enums.NvzReportOption.LivestockManureNFarmLimitReport)
        {
            SetReportDataToSession(model);
            if ((model.IsComingFromPlan.HasValue && model.IsComingFromPlan.Value))
            {
                return (flowControl: false, value: RedirectToAction(_isGrasslandDerogation, new { sessionId = model.SessionId }));
            }
            else
            {
                return (flowControl: false, value: RedirectToAction("Year", new { sessionId = model.SessionId }));
            }
        }

        return (flowControl: true, value: null);
    }
    private static void BindReportTypeName(ReportViewModel model)
    {
        if (model.FieldAndPlanReportOption != null)
        {
            BindReportTypeNameForFieldAndPlanReportOption(model);
        }
        else if (model.NVZReportOption != null)
        {
            BindReportTypeNameForNVZReportOption(model);
        }
    }

    private static void BindReportTypeNameForNVZReportOption(ReportViewModel model)
    {
        if (model.NVZReportOption == (int)NMP.Commons.Enums.NvzReportOption.NmaxReport)
        {
            model.ReportTypeName = model.Country == (int)NMP.Commons.Enums.FarmCountry.Wales ? Resource.lblMaximumNitrogenLimit : Resource.lblNMax;

        }
        else if (model.NVZReportOption == (int)NMP.Commons.Enums.NvzReportOption.LivestockManureNFarmLimitReport)
        {
            model.ReportTypeName = (model.Country == (int)NMP.Commons.Enums.FarmCountry.Wales) ? Resource.lblHoldingNitrogenLimitThe170Limit : Resource.lblLivestockManureNitrogenFarmLimit;
        }
        else if (model.NVZReportOption == (int)NMP.Commons.Enums.NvzReportOption.ExistingManureStorageCapacityReport)
        {
            model.ReportTypeName = Resource.lblExistingManureStorageCapacityReport;
        }
    }

    private static void BindReportTypeNameForFieldAndPlanReportOption(ReportViewModel model)
    {
        if (model.FieldAndPlanReportOption == (int)NMP.Commons.Enums.FieldAndPlanReportOption.CropFieldManagementReport)
        {
            model.ReportTypeName = Resource.lblFieldRecordsAndNutrientManagementPlanning;
        }
        else if (model.FieldAndPlanReportOption == (int)NMP.Commons.Enums.FieldAndPlanReportOption.LivestockNumbersReport)
        {
            model.ReportTypeName = Resource.lblLivestockNumbers;
        }
        else if (model.FieldAndPlanReportOption == (int)NMP.Commons.Enums.FieldAndPlanReportOption.ImportsAndExportsReport)
        {
            model.ReportTypeName = Resource.lblImportsExports;
        }
    }

    [HttpGet]
    public async Task<IActionResult> Year(string? q, Guid? sessionId)//success Msg
    {
        _logger.LogTrace("Report Controller : Year() action called");
        ReportViewModel? model = GetReportDataFromSession(sessionId);
        if (model == null)
        {
            return RedirectToAction(_farmListAction, "Farm", new { sessionId = sessionId });
        }
        BindNMPTFarmIdAndNameForNavigation(model);

        try
        {
            List<int> yearList = GetReportYearsList();
            int maxYear = yearList.Max();

            //fetch plan by farmId
            await FetchYearsList(model, yearList, maxYear);

            BindReportTypeName(model);
            if (!string.IsNullOrWhiteSpace(q))
            {
                TempData[_tempDataForSuccessMsg] = _reportDataProtector.Unprotect(q);
            }
            await BindYearsViewBag(model, yearList);
            SetReportDataToSession(model);
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in Year() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            if (model.ReportOption == (int)NMP.Commons.Enums.ReportOption.FieldRecordsAndPlan)
            {
                TempData["ErrorOnFieldAndPlanReports"] = ex.Message;
                return RedirectToAction("FieldAndPlanReports", new { sessionId = sessionId });
            }
            else
            {
                TempData["ErrorOnNVZComplianceReports"] = ex.Message;
                return RedirectToAction(_nVZComplianceReportsAction, new { sessionId = sessionId });
            }
        }
        return View(model);
    }



    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Year(ReportViewModel model)
    {
        _logger.LogTrace("Report Controller : Year() post action called");
        try
        {
            if (model.Year == null)
            {
                ModelState.AddModelError("Year", string.Format(Resource.lblSelectAOptionBeforeContinuing, Resource.lblYear.ToLower()));
            }
            List<int> yearList = GetReportYearsList();
            int maxYear = yearList.Max();
            await FetchYearsList(model, yearList, maxYear);

            if (model.NVZReportOption != null)
            {
                await BindYearListForExistingManureAndLivestockManure(model, yearList, maxYear);
            }
            await BindYearsViewBag(model, yearList);
            BindNMPTFarmIdAndNameForNavigation(model);
            if (!ModelState.IsValid)
            {
                return View(model);
            }
            model.IsCheckList = false;
            SetReportDataToSession(model);
            return RedirectForYear(model);
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in Year() post action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData[_errorOnYear] = ex.Message;
            return View(model);
        }
    }

    private IActionResult RedirectForYear(ReportViewModel model)
    {
        if (model.NVZReportOption == (int)NMP.Commons.Enums.NvzReportOption.LivestockManureNFarmLimitReport)
        {
            return RedirectToAction(_isGrasslandDerogation, new { sessionId = model.SessionId });
        }
        if (model.NVZReportOption == (int)NMP.Commons.Enums.NvzReportOption.ExistingManureStorageCapacityReport)
        {

            model.EncryptedHarvestYear = _farmDataProtector.Protect(model.Year.ToString());
            return RedirectToAction("ManageStorageCapacity", "StorageCapacity", new { q = model.EncryptedFarmId, isPlan = string.Empty,sessionId=model.SessionId });
        }
        return RedirectToAction(_exportFieldsOrCropTypeAction, new { sessionId = model.SessionId });
    }

    private async Task BindYearListForExistingManureAndLivestockManure(ReportViewModel model, List<int> yearList, int maxYear)
    {
        if (model.NVZReportOption == (int)NMP.Commons.Enums.NvzReportOption.LivestockManureNFarmLimitReport)
        {
            (List<NutrientsLoadingFarmDetail> nutrientsLoadingFarmDetail, Error error) = await _reportLogic.FetchNutrientsLoadingFarmDetailsByFarmId(model.FarmId.Value);
            if (string.IsNullOrWhiteSpace(error?.Message) && nutrientsLoadingFarmDetail.Count > 0 && nutrientsLoadingFarmDetail.Any(x => x.CalendarYear > maxYear))
            {
                List<int> maxYearList = nutrientsLoadingFarmDetail.Where(x => x.CalendarYear > maxYear).Select(x => x.CalendarYear.Value).ToList();
                yearList.AddRange(maxYearList);
            }
        }
        else if (model.NVZReportOption == (int)NMP.Commons.Enums.NvzReportOption.ExistingManureStorageCapacityReport)
        {
            (List<StoreCapacityResponse> storeCapacities, Error error) = await _storageCapacityLogic.FetchStoreCapacityByFarmId(model.FarmId.Value);
            if (string.IsNullOrWhiteSpace(error?.Message) && storeCapacities.Count > 0 && storeCapacities.Any(x => x.Year > maxYear))
            {
                List<int> maxYearList = storeCapacities.Where(x => x.Year > maxYear).Select(x => x.Year.Value).ToList();
                yearList.AddRange(maxYearList);
            }
        }
    }

    private async Task FetchYearsList(ReportViewModel model, List<int> yearList, int maxYear)
    {
        List<PlanSummaryResponse> PlanYearList = await _cropLogic.FetchPlanSummaryByFarmId(model.FarmId.Value, 0);//0=plan
        if (PlanYearList.Count > 0 && PlanYearList.Any(x => x.Year > maxYear))
        {
            List<int> maxYearList = PlanYearList.Where(x => x.Year > maxYear).Select(x => x.Year).ToList();
            yearList.AddRange(maxYearList);
        }
    }

    private async Task BindYearsViewBag(ReportViewModel model, List<int> yearList)
    {
        yearList = yearList.OrderByDescending(x => x).ToList();
        if (model.NVZReportOption == (int)NMP.Commons.Enums.NvzReportOption.LivestockManureNFarmLimitReport)
        {
            ViewBag.Years = await FetchYearsWithLastUpdatedDate(model.FarmId.Value, yearList);
        }
        else
        {
            ViewBag.Years = yearList;
        }

    }

    private async Task<List<ReportYearLastUpdatedDateResponse>> FetchYearsWithLastUpdatedDate(
    int farmId,
    List<int> years)
    {
        string yrs = string.Join(",", years);

        Error? error = null;

        (List<ReportYearLastUpdatedDateResponse> reportYears, error) =
            await _reportLogic.FetchLastUpdatedDateByFarmIdAndYearAsync(farmId, yrs);

        return reportYears.Select(x => new ReportYearLastUpdatedDateResponse
        {
            Year = x.Year,
            LastUpdatedDate = x.LastUpdatedDate != null
                ? string.Format(
                    Resource.lblLastUpdatedOn,
                    x.LastUpdatedDate)
                : null
        }).ToList();
    }
    [HttpGet]
    public async Task<IActionResult> IsGrasslandDerogation(Guid? sessionId)
    {
        _logger.LogTrace("Report Controller : IsGrasslandDerogation() action called");
        ReportViewModel? model = GetReportDataFromSession(sessionId);
        if (model == null)
        {
            return RedirectToAction(_farmListAction, "Farm", new { sessionId = sessionId });
        }
        BindNMPTFarmIdAndNameForNavigation(model);

        try
        {
            if (!model.IsCheckList)
            {
                (NutrientsLoadingFarmDetail? nutrientsLoadingFarmDetails, Error error) = await _reportLogic.FetchNutrientsLoadingFarmDetailsByFarmIdAndYearAsync(model.FarmId ?? 0, model.Year ?? 0);
                if (!string.IsNullOrWhiteSpace(error?.Message))
                {
                    TempData["FetchNutrientsLoadingFarmDetailsError"] = error.Message;
                    return View(model);
                }
                if (nutrientsLoadingFarmDetails != null)
                {
                    model.IsGrasslandDerogation = nutrientsLoadingFarmDetails.Derogation;
                    model.TotalFarmArea = nutrientsLoadingFarmDetails.TotalFarmed;
                    model.TotalAreaInNVZ = nutrientsLoadingFarmDetails.LandInNVZ;

                    SetReportDataToSession(model);
                    return RedirectToAction(_livestockManureNitrogenReportChecklist, new { sessionId = sessionId });
                }
                else
                {
                    model.IsGrasslandDerogation = null;
                    model.TotalFarmArea = null;
                    model.TotalAreaInNVZ = null;
                    model.IsAnyLivestockNumber = null;
                    model.IsAnyLivestockImport = null;
                    model.IsAnyLivestockExport = null;
                    SetReportDataToSession(model);
                }


            }
            (bool flowControl, IActionResult value) = await DerogationRedirect(model);
            if (!flowControl)
            {
                return value;
            }
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in IsGrasslandDerogation() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData[_errorOnYear] = ex.Message;
            return RedirectToAction("Year", new { sessionId = sessionId });
        }
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> IsGrasslandDerogation(ReportViewModel model)
    {
        _logger.LogTrace("Report Controller : IsGrasslandDerogation() post action called");
        try
        {
            if (model.IsGrasslandDerogation == null)
            {
                ModelState.AddModelError(_isGrasslandDerogation, string.Format(Resource.lblSelectAOptionBeforeContinuing, Resource.lblYear.ToLower()));
            }
            BindNMPTFarmIdAndNameForNavigation(model);
            if (!ModelState.IsValid)
            {
                return View(model);
            }
            if (model.IsGrasslandDerogation == false)
            {
                model.GrassPercentage = null;
            }

            var (savedData, error) = await SaveGrasslandDerogationAsync(model);
            if (savedData == null && !string.IsNullOrWhiteSpace(error?.Message))
            {
                TempData["DerogationSaveError"] = error.Message;
                return View(model);
            }
            SetReportDataToSession(model);

            return RedirectToAction(_livestockManureNitrogenReportChecklist, new { sessionId = model.SessionId });
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in IsGrasslandDerogation() post action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["ErrorOnIsGrasslandDerogation"] = ex.Message;
            return View(model);
        }
    }

    private async Task<(bool flowControl, IActionResult value)> DerogationRedirect(ReportViewModel model)
    {
        if (model.Country == (int)NMP.Commons.Enums.FarmCountry.Wales || model.FarmRB209CountryID == (int)NMP.Commons.Enums.RB209Country.Scotland)
        {
            model.IsGrasslandDerogation = false;
            var (savedData, error) = await SaveGrasslandDerogationAsync(model);
            if (savedData == null && !string.IsNullOrWhiteSpace(error?.Message))
            {
                TempData["DerogationSaveError"] = error.Message;
                return (flowControl: false, value: View(model));
            }
            SetReportDataToSession(model);

            return (flowControl: false, value: RedirectToAction(model.FarmRB209CountryID == (int)NMP.Commons.Enums.RB209Country.Scotland ? _farmAreaForLivestockManureAction : _livestockManureNitrogenReportChecklist, new { sessionId = model.SessionId }));
        }

        return (flowControl: true, value: null);
    }

    private async Task<(List<NutrientsLoadingManures>, List<NutrientsLoadingLiveStockViewModel>)> BindViewBegForLivestockManureCheckList(ReportViewModel model)
    {
        (List<NutrientsLoadingManures> nutrientsLoadingManuresList, _) = await _reportLogic.FetchNutrientsLoadingManuresByFarmId(model.FarmId.Value, model.Year ?? 0);
        if (nutrientsLoadingManuresList.Count > 0)
        {           
            ViewBag.NutrientsLoadingManuresImportData = nutrientsLoadingManuresList.Where(x => x.ManureLookupType == Resource.lblImport).ToList();
            ViewBag.NutrientsLoadingManuresExportData = nutrientsLoadingManuresList.Where(x => x.ManureLookupType == Resource.lblExport).ToList();
        }
        
            ViewBag.EncryptedImport = _reportDataProtector.Protect(Resource.lblImport);
            ViewBag.EncryptedExport = _reportDataProtector.Protect(Resource.lblExport);
        
        (List<NutrientsLoadingLiveStockViewModel> nutrientsLoadingLiveStockList, _) = await _reportLogic.FetchLivestockByFarmIdAndYear(model.FarmId.Value, model.Year ?? 0, IsScotland(model));
        ViewBag.NutrientLivestockData = nutrientsLoadingLiveStockList;
        return (nutrientsLoadingManuresList, nutrientsLoadingLiveStockList);
    }

    [HttpGet]
    public async Task<IActionResult> LivestockManureNitrogenReportChecklist(string? q, string? r, Guid? sessionId)
    {
        _logger.LogTrace("Report Controller : LivestockManureNitrogenReportChecklist() action called");
        ReportViewModel? model = GetReportDataFromSession(sessionId);
        if (model == null)
        {
            return RedirectToAction(_farmListAction, "Farm", new { sessionId = sessionId });
        }
        try
        {
            Error? error = null;
            if (model.FarmId != null && model.Country == null)
            {
                (FarmResponse? farm, error) = await _farmLogic.FetchFarmByIdAsync(model.FarmId.Value);
                if (farm != null)
                {
                    model.Country = farm.CountryID;
                    model.FarmName = farm.Name;
                }
            }
            BindNMPTFarmIdAndNameForNavigation(model);
            model.IsCheckList = true;
            model.IsManageImportExport = false;
            model.EncryptedHarvestYear = _farmDataProtector.Protect(model.Year.ToString());
            if (!string.IsNullOrWhiteSpace(q))
            {
                model.IsComingFromSuccessMsg = true;
            }
            (NutrientsLoadingFarmDetail? nutrientsLoadingFarmDetails, error) = await _reportLogic.FetchNutrientsLoadingFarmDetailsByFarmIdAndYearAsync(model.FarmId ?? 0, model.Year ?? 0);
            if (nutrientsLoadingFarmDetails != null)
            {
                model.IsGrasslandDerogation = nutrientsLoadingFarmDetails.Derogation;
                model.TotalFarmArea = nutrientsLoadingFarmDetails.TotalFarmed;
                model.TotalAreaInNVZ = nutrientsLoadingFarmDetails.LandInNVZ;
                model.GrassPercentage = nutrientsLoadingFarmDetails.GrassPercentage;
                model.IsAnyLivestockNumber = nutrientsLoadingFarmDetails.IsAnyLivestockNumber;
                model.IsAnyLivestockImport = nutrientsLoadingFarmDetails.IsAnyLivestockImport;
                model.IsAnyLivestockExport = nutrientsLoadingFarmDetails.IsAnyLivestockExport;
                if (nutrientsLoadingFarmDetails.IsAnyLivestockNumber != null)
                {
                    ViewBag.IsAnyLivestockNumberFromFarmDetail = true;
                }
                if (nutrientsLoadingFarmDetails.IsAnyLivestockImport != null)
                {
                    ViewBag.IsAnyLivestockImportFromFarmDetail = true;
                }
                if (nutrientsLoadingFarmDetails.IsAnyLivestockExport != null)
                {
                    ViewBag.IsAnyLivestockExportFromFarmDetail = true;
                }
            }
            SetReportDataToSession(model);

            if (!string.IsNullOrWhiteSpace(r))
            {
                TempData["succesMsgContent"] = _reportDataProtector.Unprotect(r);
            }
            await BindViewBegForLivestockManureCheckList(model);

            SetReportDataToSession(model);
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in LivestockManureNitrogenReportChecklist() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["ErrorOnLivestockManureNitrogenReportChecklist"] = ex.Message;
            return View(model);

        }
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> LivestockManureNitrogenReportChecklist(ReportViewModel model)
    {
        _logger.LogTrace("Report Controller : LivestockManureNitrogenReportChecklist() post action called");
        try
        {
            (List<NutrientsLoadingManures> nutrientsLoadingManuresList, List<NutrientsLoadingLiveStockViewModel> nutrientsLoadingLiveStockList) = await BindViewBegForLivestockManureCheckList(model);

            (NutrientsLoadingFarmDetail? nutrientsLoadingFarmDetails, Error error) = await _reportLogic.FetchNutrientsLoadingFarmDetailsByFarmIdAndYearAsync(model.FarmId ?? 0, model.Year ?? 0);
            if (nutrientsLoadingFarmDetails != null)
            {
                model.IsGrasslandDerogation = nutrientsLoadingFarmDetails.Derogation;
                model.TotalFarmArea = nutrientsLoadingFarmDetails.TotalFarmed;
                model.TotalAreaInNVZ = nutrientsLoadingFarmDetails.LandInNVZ;
                if (nutrientsLoadingFarmDetails.IsAnyLivestockNumber != null || nutrientsLoadingLiveStockList.Count > 0)
                {
                    ViewBag.IsAnyLivestockNumberFromFarmDetail = true;
                }
                if (nutrientsLoadingFarmDetails.IsAnyLivestockImport != null || nutrientsLoadingManuresList.Any(x => x.ManureLookupType == Resource.lblImport))
                {
                    ViewBag.IsAnyLivestockImportFromFarmDetail = true;
                }
                if (nutrientsLoadingFarmDetails.IsAnyLivestockExport != null || nutrientsLoadingManuresList.Any(x => x.ManureLookupType == Resource.lblExport))
                {
                    ViewBag.IsAnyLivestockExportFromFarmDetail = true;
                }
            }
            ValidateForLiveStockManureReportCheckList(model, nutrientsLoadingManuresList, nutrientsLoadingLiveStockList);
            model.EncryptedHarvestYear = _farmDataProtector.Protect(model.Year.ToString());
            BindNMPTFarmIdAndNameForNavigation(model);

            if (!ModelState.IsValid)
            {
                if (model.FarmId != null && model.Country == null)
                {
                    (FarmResponse? farm, error) = await _farmLogic.FetchFarmByIdAsync(model.FarmId.Value);

                    model.Country = farm?.CountryID;
                }
                return View("~/Views/Report/LivestockManureNitrogenReportChecklist.cshtml", model);
            }


            SetReportDataToSession(model);
            return RedirectToAction("LivestockManureNFarmLimitReport", new { sessionId = model.SessionId });
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in LivestockManureNitrogenReportChecklist() post action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData[_tempDataErrorOnLivestockManureNitrogenReport] = ex.Message;
            return View(model);
        }
    }

    private void ValidateForLiveStockManureReportCheckList(ReportViewModel model, List<NutrientsLoadingManures> nutrientsLoadingManuresList, List<NutrientsLoadingLiveStockViewModel> nutrientsLoadingLiveStockList)
    {
        if (model.IsGrasslandDerogation == null)
        {
            ModelState.AddModelError(string.Empty, string.Format(Resource.MsgDerogationForYearMustBeCompleted, model.Year));
        }

        if (model.TotalFarmArea == null || ((model.Country == (int)NMP.Commons.Enums.FarmCountry.England || model.Country == (int)NMP.Commons.Enums.FarmCountry.Scotland) && model.TotalAreaInNVZ == null))
        {
            ModelState.AddModelError(string.Empty, string.Format(Resource.MsgFarmAreaForYearMustBeCompleted, model.Year));
        }

        if (!model.IsAnyLivestockNumber.HasValue && nutrientsLoadingLiveStockList.Count == 0 &&
            ViewBag.IsAnyLivestockNumberFromFarmDetail == null)
        {
            ModelState.AddModelError(string.Empty, string.Format(Resource.MsgLivestockNumbersForYearMustBeCompleted, model.Year));
        }
        ValidateImportExportForLivestockCheckList(model, nutrientsLoadingManuresList);
    }

    private void ValidateImportExportForLivestockCheckList(ReportViewModel model, List<NutrientsLoadingManures> nutrientsLoadingManuresList)
    {
            if (!model.IsAnyLivestockImport.HasValue && !nutrientsLoadingManuresList.Any(x => x.ManureLookupType == Resource.lblImport) &&
         ViewBag.IsAnyLivestockImportFromFarmDetail == null)
            {
                ModelState.AddModelError(string.Empty, string.Format(Resource.MsgImportsOfManureForMustBeCompleted, model.Year));
            }
            if (!model.IsAnyLivestockExport.HasValue && !nutrientsLoadingManuresList.Any(x => x.ManureLookupType == Resource.lblExport) &&
         ViewBag.IsAnyLivestockExportFromFarmDetail == null)
            {
                ModelState.AddModelError(string.Empty, string.Format(Resource.MsgExportsOfManureForMustBeCompleted, model.Year));
            }
        
    }

    [HttpGet]
    public async Task<IActionResult> FarmAreaForLivestockManure(Guid? sessionId)
    {
        _logger.LogTrace("Report Controller : FarmAreaForLivestockManure() action called");
        ReportViewModel? model = GetReportDataFromSession(sessionId);
        if (model == null)
        {
            return RedirectToAction(_farmListAction, "Farm", new { sessionId = sessionId });
        }
        BindNMPTFarmIdAndNameForNavigation(model);
        try
        {
            if (model.FarmId != null && model.Country == null)
            {
                (FarmResponse? farm, _) = await _farmLogic.FetchFarmByIdAsync(model.FarmId.Value);
                if (farm != null)
                {
                    model.Country = farm.CountryID;
                }
            }
            if (!model.IsCheckList && model.FarmRB209CountryID == (int)NMP.Commons.Enums.RB209Country.Scotland)
            {
                (bool flowControl, IActionResult value) = await RedirectForScotland(model);
                if (!flowControl)
                {
                    return value;
                }
            }
            SetReportDataToSession(model);
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in FarmAreaForLivestockManure() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);

            TempData[_tempDataErrorOnLivestockManureNitrogenReport] = ex.Message;
            return RedirectToAction(_livestockManureNitrogenReportChecklist, new { sessionId = sessionId });

        }
        return View(model);
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> FarmAreaForLivestockManure(ReportViewModel model)
    {
        _logger.LogTrace("Report Controller : FarmAreaForLivestockManure() post action called");
        try
        {
            Error? error = null;
            string totalFarmAreaKey = "TotalFarmArea";
            string totalAreaInNVZKey = "TotalAreaInNVZ";
            if (model.FarmId != null && model.Country == null)
            {
                (FarmResponse? farm, error) = await _farmLogic.FetchFarmByIdAsync(model.FarmId.Value);

                model.Country = farm?.CountryID;

            }

            ValidationForFarmAreaLivestockManure(model, totalFarmAreaKey, totalAreaInNVZKey);

            BindNMPTFarmIdAndNameForNavigation(model);
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (model.Country == (int)NMP.Commons.Enums.FarmCountry.Wales)
            {
                model.TotalAreaInNVZ = model.TotalFarmArea;
            }

            (var NutrientsLoadingFarmDetailsData, error) = await BindNutrientsLoadingFarmDetailData(model);
            if (NutrientsLoadingFarmDetailsData != null && string.IsNullOrWhiteSpace(error?.Message))
            {
                (_, _) = await _reportLogic.UpdateNutrientsLoadingFarmDetailsAsync(NutrientsLoadingFarmDetailsData);

            }
            if (!string.IsNullOrWhiteSpace(error?.Message))
            {
                TempData["FarmDetailsSaveError"] = error.Message;
                return View(model);
            }

            SetReportDataToSession(model);

            return RedirectToAction(_livestockManureNitrogenReportChecklist, new { sessionId = model.SessionId });
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in FarmAreaForLivestockManure() post action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["ErrorOnFarmAreaForLivestockManure"] = ex.Message;
            return View(model);
        }
    }
    private async Task<(bool flowControl, IActionResult value)> RedirectForScotland(ReportViewModel model)
    {
        (NutrientsLoadingFarmDetail? nutrientsLoadingFarmDetails, Error error) = await _reportLogic.FetchNutrientsLoadingFarmDetailsByFarmIdAndYearAsync(model.FarmId ?? 0, model.Year ?? 0);
        if (!string.IsNullOrWhiteSpace(error?.Message))
        {
            TempData["ErrorOnFarmAreaForLivestockManure"] = error.Message;
            return (flowControl: false, value: View(model));
        }
        if (nutrientsLoadingFarmDetails != null)
        {
            model.IsGrasslandDerogation = nutrientsLoadingFarmDetails.Derogation;
            if (nutrientsLoadingFarmDetails.TotalFarmed != null)
            {
                model.TotalFarmArea = nutrientsLoadingFarmDetails.TotalFarmed;
                model.TotalAreaInNVZ = nutrientsLoadingFarmDetails.LandInNVZ;
            }
            else
            {
                return (flowControl: false, value: View(model));
            }


            SetReportDataToSession(model);
            return (flowControl: false, value: RedirectToAction(_livestockManureNitrogenReportChecklist, new { sessionId = model.SessionId }));
        }

        return (flowControl: true, value: null);
    }

    private void ValidationForFarmAreaLivestockManure(ReportViewModel model, string totalFarmAreaKey, string totalAreaInNVZKey)
    {
        if (model.TotalFarmArea == null)
        {
            ModelState.AddModelError(totalFarmAreaKey, Resource.MsgEnterTotalFarmArea);
        }

        if (model.TotalAreaInNVZ == null && (model.Country != null && model.Country != (int)NMP.Commons.Enums.FarmCountry.Wales))
        {
            ModelState.AddModelError(totalAreaInNVZKey, Resource.MsgEnterTotalAreaInNVZ);
        }

        if (model.TotalAreaInNVZ > 99999 && (model.Country != null && model.Country != (int)NMP.Commons.Enums.FarmCountry.Wales))
        {
            ModelState.AddModelError(totalAreaInNVZKey, string.Format(Resource.MsgEnterValueInBetween, Resource.lblTotalAreaInAnNvz.ToLower(), 0, 99999));
        }

        if (model.IsGrasslandDerogation == true)
        {
            ValidateGrassPercentage(model);
        }

        if (model.TotalFarmArea <= 0)
        {
            ModelState.AddModelError(totalFarmAreaKey, Resource.MsgTotalFarmAreaShouldBeGreaterThanZero);
        }

        if (model.TotalFarmArea > 99999)
        {
            ModelState.AddModelError(totalFarmAreaKey, string.Format(Resource.MsgEnterValueInBetween, Resource.lblTotalFarmArea.ToLower(), 1, 99999));
        }

        if (model.TotalAreaInNVZ < 0)
        {
            ModelState.AddModelError(totalAreaInNVZKey, Resource.MsgTotalAreaInNVZShouldNotBeLessThanZero);
        }

        if (model.TotalAreaInNVZ > model.TotalFarmArea)
        {
            ModelState.AddModelError(totalAreaInNVZKey, Resource.MsgTotalAreaInNVZShouldNotBeMoreThanTotalFarmArea);
        }

        if (model.TotalFarmArea != null && (ModelState.ContainsKey(totalFarmAreaKey) && Math.Round(model.TotalFarmArea.Value, 2) != model.TotalFarmArea))
        {
            ModelState.AddModelError(totalFarmAreaKey, string.Format(Resource.lblFarmAreaCanHaveOnlyTwoDecimalPlace, Resource.lblTotalFarmArea.ToLower()));
        }

        if (model.TotalAreaInNVZ != null && (ModelState.ContainsKey(totalAreaInNVZKey) && Math.Round(model.TotalAreaInNVZ.Value, 2) != model.TotalAreaInNVZ))
        {
            ModelState.AddModelError(totalAreaInNVZKey, string.Format(Resource.lblFarmAreaCanHaveOnlyTwoDecimalPlace, Resource.lblTotalAreaInAnNvz));
        }
    }

    private void ValidateGrassPercentage(ReportViewModel model)
    {
        string _grassPercentage = "GrassPercentage";
        if (model.GrassPercentage == null)
        {
            ModelState.AddModelError(_grassPercentage, Resource.MsgEnterThePercentageOfTheLandIsFarmedAsGrass);
        }
        if ((!ModelState.IsValid) && ModelState.ContainsKey(_grassPercentage))
        {
            var grassPercentageError = ModelState[_grassPercentage]?.Errors.Count > 0 ?
                            ModelState[_grassPercentage]?.Errors[0].ErrorMessage.ToString() : null;

            if (grassPercentageError != null && grassPercentageError.Equals(string.Format(Resource.lblEnterNumericValue, ModelState[_grassPercentage]?.RawValue, Resource.lblGrassPercentage)))
            {
                ModelState[_grassPercentage]?.Errors.Clear();
                ModelState[_grassPercentage]?.Errors.Add(string.Format(Resource.MsgEnterAnAmountBetweenXAndYWithNoDecimalPlaces, 80, 100));
            }
        }
    }

    public async Task<IActionResult> BackCheckList(Guid? sessionId)
    {
        _logger.LogTrace("Report Controller : BackCheckList() action called");
        ReportViewModel? model = GetReportDataFromSession(sessionId);
        if (model == null)
        {
            return RedirectToAction(_farmListAction, "Farm", new { sessionId = sessionId });
        }

        try
        {
            model.IsCheckList = false;
            SetReportDataToSession(model);

            if (model.IsComingFromSuccessMsg.HasValue && model.IsComingFromSuccessMsg.Value)
            {
                model.IsComingFromSuccessMsg = false;
                return RedirectToAction(_manageImportExportAction, new
                {
                    q = model.EncryptedFarmId,
                    y = _farmDataProtector.Protect(model.Year.ToString()),
                    sessionId = sessionId
                });
            }
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in BackCheckList() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);

            TempData[_tempDataErrorOnLivestockManureNitrogenReport] = ex.Message;
            return RedirectToAction(_livestockManureNitrogenReportChecklist, new { sessionId = sessionId });
        }

        (NutrientsLoadingFarmDetail? nutrientsLoadingFarmDetails, Error error) = await _reportLogic.FetchNutrientsLoadingFarmDetailsByFarmIdAndYearAsync(model.FarmId ?? 0, model.Year ?? 0);
        if (!string.IsNullOrWhiteSpace(error?.Message))
        {
            TempData[_tempDataErrorOnLivestockManureNitrogenReport] = error.Message;
            return RedirectToAction(_livestockManureNitrogenReportChecklist, new { sessionId = sessionId });
        }
        if (nutrientsLoadingFarmDetails != null)
        {
            if (model.IsComingFromPlan.HasValue && (!model.IsComingFromPlan.Value))
            {
                return RedirectToAction("Year", new { sessionId = sessionId });
            }
            else
            {
                return RedirectToAction(_nVZComplianceReportsAction, new { sessionId = sessionId });
            }
        }
        else
        {
            return RedirectToAction(model.FarmRB209CountryID == (int)NMP.Commons.Enums.RB209Country.Scotland ? _farmAreaForLivestockManureAction : _isGrasslandDerogation, new { sessionId = sessionId });
        }
    }

    [HttpGet]
    public async Task<IActionResult> IsAnyLivestockImport(Guid? sessionId)
    {
        _logger.LogTrace("Report Controller : IsAnyLivestockImport() action called");
        ReportViewModel? model = GetReportDataFromSession(sessionId);
        if (model == null)
        {
            return RedirectToAction(_farmListAction, "Farm", new { sessionId = sessionId });
        }
        BindNMPTFarmIdAndNameForNavigation(model);
        (NutrientsLoadingFarmDetail? nutrientsLoadingFarmDetails, _) = await _reportLogic.FetchNutrientsLoadingFarmDetailsByFarmIdAndYearAsync(model.FarmId ?? 0, model.Year ?? 0);
        if (nutrientsLoadingFarmDetails != null)
        {
            model.IsAnyLivestockImport = nutrientsLoadingFarmDetails.IsAnyLivestockImport;
        }
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> IsAnyLivestockImport(ReportViewModel model)
    {
        _logger.LogTrace("Report Controller : IsAnyLivestockImport() post action called");
        try
        {
            if (model.IsAnyLivestockImport == null)
            {
                string validationMsg = model.FarmRB209CountryID == (int)NMP.Commons.Enums.RB209Country.Scotland ? Resource.MsgSelectYesIfYouHadAnyImportsOfLivestockManure : Resource.MsgSelectYesIfYouHadAnyImportsOrExportsOfLivestockManure;
                ModelState.AddModelError(_isAnyLivestockImportAction, validationMsg);
            }

            BindNMPTFarmIdAndNameForNavigation(model);
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (model.IsAnyLivestockImport.HasValue && !model.IsAnyLivestockImport.Value)
            {
                (model, Error? error) = await AddOrUpdateFarmDetailData(model);

                SetReportDataToSession(model);
                if (!string.IsNullOrWhiteSpace(error?.Message))
                {
                    TempData[_tempDataErrorOnLivestockManureNitrogenReport] = error.Message;
                    return RedirectToAction(_livestockManureNitrogenReportChecklist, new { sessionId = model.SessionId });
                }
                return RedirectToAction(_livestockManureNitrogenReportChecklist, new { sessionId = model.SessionId });
            }
            else
            {
                
                    model.ImportExport = (int)NMP.Commons.Enums.ImportExport.Import;
                    SetReportDataToSession(model);
                    return RedirectToAction(_manureType, new { sessionId = model.SessionId });
               
            }
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in IsAnyLivestockImport() post action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["ErrorOnIsAnyLivestockImport"] = ex.Message;
            return View(model);
        }
    }

    private async Task<(ReportViewModel?, Error?)> AddOrUpdateFarmDetailData(ReportViewModel model)
    {
        model.IsCheckAnswer = false;
        if (model.Country == (int)NMP.Commons.Enums.FarmCountry.Wales)
        {
            model.TotalAreaInNVZ = model.TotalFarmArea;
        }
        var (NutrientsLoadingFarmDetailsData, error) = await BindNutrientsLoadingFarmDetailData(model);
        if (NutrientsLoadingFarmDetailsData != null)
        {
            await _reportLogic.AddNutrientsLoadingFarmDetailsAsync(NutrientsLoadingFarmDetailsData);
        }
        return (model, error);
    }

    [HttpGet]
    public async Task<IActionResult> IsAnyLivestockExport(Guid? sessionId)
    {
        _logger.LogTrace("Report Controller : IsAnyLivestockExport() action called");
        ReportViewModel? model = GetReportDataFromSession(sessionId);
        if (model == null)
        {
            return RedirectToAction(_farmListAction, "Farm", new { sessionId = sessionId });
        }
        BindNMPTFarmIdAndNameForNavigation(model);
        (NutrientsLoadingFarmDetail? nutrientsLoadingFarmDetails, _) = await _reportLogic.FetchNutrientsLoadingFarmDetailsByFarmIdAndYearAsync(model.FarmId ?? 0, model.Year ?? 0);
        if (nutrientsLoadingFarmDetails != null)
        {
            model.IsAnyLivestockExport = nutrientsLoadingFarmDetails.IsAnyLivestockExport;
        }
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> IsAnyLivestockExport(ReportViewModel model)
    {
        _logger.LogTrace("Report Controller : IsAnyLivestockExport() post action called");
        try
        {
            if (model.IsAnyLivestockExport == null)
            {
                string validationMsg = model.FarmRB209CountryID == (int)NMP.Commons.Enums.RB209Country.Scotland ? Resource.MsgSelectYesIfYouHadAnyImportsOfLivestockManure : Resource.MsgSelectYesIfYouHadAnyImportsOrExportsOfLivestockManure;
                ModelState.AddModelError(_isAnyLivestockExportAction, validationMsg);
            }

            BindNMPTFarmIdAndNameForNavigation(model);
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (model.IsAnyLivestockExport.HasValue && !model.IsAnyLivestockExport.Value)
            {
                model.IsCheckAnswer = false;
                if (model.Country == (int)NMP.Commons.Enums.FarmCountry.Wales)
                {
                    model.TotalAreaInNVZ = model.TotalFarmArea;
                }
                var (NutrientsLoadingFarmDetailsData, error) = await BindNutrientsLoadingFarmDetailData(model);
                if (NutrientsLoadingFarmDetailsData != null)
                {
                    await _reportLogic.AddNutrientsLoadingFarmDetailsAsync(NutrientsLoadingFarmDetailsData);
                }

                SetReportDataToSession(model);
                if (!string.IsNullOrWhiteSpace(error?.Message))
                {
                    TempData[_tempDataErrorOnLivestockManureNitrogenReport] = error.Message;
                    return RedirectToAction(_livestockManureNitrogenReportChecklist, new { sessionId = model.SessionId });
                }
                return RedirectToAction(_livestockManureNitrogenReportChecklist, new { sessionId = model.SessionId });
            }
            else
            {
                model.ImportExport = (int)NMP.Commons.Enums.ImportExport.Export;
                SetReportDataToSession(model);

                return RedirectToAction(_manureType, new { sessionId = model.SessionId });
            }
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in IsAnyLivestockExport() post action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["ErrorOnIsAnyLivestockExport"] = ex.Message;
            return View(model);
        }
    }

    [HttpGet]
    public IActionResult ImportExportOption(string? q, string? r, Guid? sessionId)
    {
        _logger.LogTrace("Report Controller : ImportExportOption() action called");
        ReportViewModel? model = GetReportDataFromSession(sessionId);
        if (model == null)
        {
            return RedirectToAction(_farmListAction, "Farm", new { sessionId = sessionId });
        }
        BindNMPTFarmIdAndNameForNavigation(model);

        try
        {
            if (!string.IsNullOrWhiteSpace(r))
            {
                int? year = Convert.ToInt32(_farmDataProtector.Unprotect(r));

                model.Year = year;
                model.EncryptedHarvestYear = r;
                model.IsComingFromImportExportOverviewPage = r;
                model.IsCheckList = false;

            }

            SetReportDataToSession(model);
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in ImportExportOption() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["ErrorOnIsAnyLivestockImportExport"] = ex.Message;
            return RedirectToAction(_isAnyLivestockImportAction, new { sessionId = sessionId });
        }
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ImportExportOption(ReportViewModel model)
    {
        _logger.LogTrace("Report Controller : ImportExportOption() post action called");
        try
        {
            if (model.ImportExport == null)
            {
                ModelState.AddModelError("ImportExport", Resource.MsgSelectAnOptionBeforeContinuing);
            }
            BindNMPTFarmIdAndNameForNavigation(model);

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            model.EncryptedHarvestYear = _farmDataProtector.Protect(model.Year.ToString());
            SetReportDataToSession(model);
            if (model.IsCheckAnswer)
            {
                return RedirectToAction(_livestockImportExportCheckAnswerAction, new { sessionId = model.SessionId });
            }

            return RedirectToAction(_manureType, new { sessionId = model.SessionId });
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in ImportExportOption() post action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData[_tempDataErrorOnImportExportOption] = ex.Message;
            return View(model);
        }
    }

    private void BindImportExportForManureType(string? q, ReportViewModel model)
    {
        if (!string.IsNullOrWhiteSpace(q))
        {
            string import = _reportDataProtector.Unprotect(q);
            if (!string.IsNullOrWhiteSpace(import))
            {
                if (import == Resource.lblImport)
                {
                    model.IsImport = true;
                    model.ImportExport = (int)NMP.Commons.Enums.ImportExport.Import;
                }
                else
                {
                    model.IsImport = false;
                    model.ImportExport = (int)NMP.Commons.Enums.ImportExport.Export;
                }
            }
        }
    }
    [HttpGet]
    public async Task<IActionResult> ManureType(string? q,Guid? sessionId)
    {
        _logger.LogTrace("Report Controller : ManureType() action called");
        ReportViewModel? model = GetReportDataFromSession(sessionId);
        if (model == null)
        {
            return RedirectToAction(_farmListAction, "Farm", new { sessionId = sessionId });
        }

        BindNMPTFarmIdAndNameForNavigation(model);
        try
        {
            (FarmResponse? farm, Error? error) = await _farmLogic.FetchFarmByIdAsync(model.FarmId.Value);

            if (string.IsNullOrWhiteSpace(error?.Message) && farm != null)
            {
                int manureGroup = model.ManureGroupIdForFilter == null ? (int)NMP.Commons.Enums.ManureGroup.LivestockManure
                : model.ManureGroupIdForFilter.Value;
                model.ManureGroupIdForFilter = manureGroup;
                model.ManureGroupId = manureGroup;
                (List<ManureType> ManureTypes, error) = await _mannerLogic.FetchManureTypeList(manureGroup, farm.CountryID.Value);
                if ((error == null || string.IsNullOrWhiteSpace(error.Message)) && ManureTypes != null && ManureTypes.Count > 0)
                {
                    var SelectListItem = ManureTypes.Select(f => new SelectListItem
                    {
                        Value = f.Id.ToString(),
                        Text = f.Name
                    }).ToList();
                    ViewBag.ManureTypeList = SelectListItem.ToList();
                }
            }

            BindImportExportForManureType(q, model);

            SetReportDataToSession(model);
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in ManureType() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            if (model.IsImport == null)
            {
                TempData[_tempDataErrorOnImportExportOption] = ex.Message;
                return RedirectToAction(_importExportOptionAction, new { sessionId = sessionId });
            }
            else
            {
                TempData[_tempDataManageImportExportError] = ex.Message;
                return RedirectToAction(_manageImportExportAction, new
                {
                    q = model.EncryptedFarmId,
                    y = _farmDataProtector.Protect(model.Year.ToString()),
                    sessionId = sessionId
                });
            }

        }
        return View(model);
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ManureType(ReportViewModel model)
    {
        _logger.LogTrace("Report Controller : ManureType() post action called");
        try
        {
            if (model.ManureTypeId == null)
            {
                ModelState.AddModelError("ManureTypeId", Resource.MsgSelectAnOptionBeforeContinuing);
            }

            Error? error = null;
            BindNMPTFarmIdAndNameForNavigation(model);
            if (!ModelState.IsValid)
            {
                error = await BindDataIfModelInValidForManureType(model, error);
                return View(model);
            }

            (error, ManureType? manureType) = await BindManureDataForManureType(model, error);

            ReportViewModel? reportViewModel = GetReportDataFromSession(model.SessionId);

            error = await BindDefaultValueOfManureType(model, error, manureType, reportViewModel);
            if (!string.IsNullOrWhiteSpace(error?.Message))
            {
                TempData["ErrorOnManureType"] = error.Message;
                return View(model);
            }
            SetReportDataToSession(model);
            if (model.ManureTypeId == (int)ManureTypes.OtherSolidMaterials || model.ManureTypeId == (int)ManureTypes.OtherLiquidMaterials)
            {
                return RedirectToAction("OtherMaterialName", new { sessionId = model.SessionId });
            }
            else
            {
                model.OtherMaterialName = null;
                SetReportDataToSession(model);
            }

            return RedirectForManureType(model);
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in ManureType() post action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["ErrorOnManureType"] = ex.Message;
            return View(model);
        }
    }

    private async Task<Error?> BindDataIfModelInValidForManureType(ReportViewModel model, Error? error)
    {
        (FarmResponse? farm, error) = await _farmLogic.FetchFarmByIdAsync(model.FarmId.Value);
        if (string.IsNullOrWhiteSpace(error?.Message) && farm != null)
        {
            int manureGroup = model.ManureGroupIdForFilter == null ? (int)NMP.Commons.Enums.ManureGroup.LivestockManure
            : model.ManureGroupIdForFilter.Value;
            (List<ManureType> manureTypes, error) = await _mannerLogic.FetchManureTypeList(manureGroup, farm.CountryID.Value);
            if (manureTypes != null && manureTypes.Count > 0)
            {
                var SelectListItem = manureTypes.Select(f => new SelectListItem
                {
                    Value = f.Id.ToString(),
                    Text = f.Name
                }).ToList();
                ViewBag.ManureTypeList = SelectListItem.ToList();
            }
        }

        return error;
    }

    private async Task<(Error? error, ManureType? manureType)> BindManureDataForManureType(ReportViewModel model, Error? error)
    {
        (ManureType? manureType, error) = await _mannerLogic.FetchManureTypeByManureTypeId(model.ManureTypeId.Value);
        if ((error == null || string.IsNullOrWhiteSpace(error.Message)) && manureType != null)
        {
            model.IsManureTypeLiquid = manureType.IsLiquid.Value;
            model.ManureTypeName = manureType.Name;
        }

        if (model.ManureGroupIdForFilter.HasValue)
        {
            model.ManureGroupId = model.ManureGroupIdForFilter;
        }

        return (error, manureType);
    }

    private IActionResult RedirectForManureType(ReportViewModel model)
    {
        if (model.IsDefaultValueChange && model.IsCheckAnswer)
        {
            return RedirectToAction("LivestockDefaultNutrientValue", new { sessionId = model.SessionId });
        }
        else if (!model.IsDefaultValueChange && model.IsCheckAnswer)
        {
            return RedirectToAction(_livestockImportExportCheckAnswerAction, new { sessionId = model.SessionId });
        }

        return RedirectToAction(_tempDataLivestockImportExportDate, new { sessionId = model.SessionId });
    }

    private async Task<Error> BindDefaultValueOfManureType(ReportViewModel model, Error error, ManureType? manureType, ReportViewModel? reportViewModel)
    {
        if (reportViewModel != null && reportViewModel.ManureTypeId != model.ManureTypeId)
        {
            model.IsDefaultValueChange = true;
            model.IsManureTypeChange = true;
            model.IsCalculateBasedOnDryMatter = false;
            if (manureType != null && reportViewModel.ManureTypeId != null)
            {
                model.ManureType = manureType;
                model.DryMatterPercent = manureType.DryMatter;
                model.NH4N = manureType.NH4N;
                model.NO3N = manureType.NO3N;
                model.SO3 = manureType.SO3;
                model.K2O = manureType.K2O;
                model.MgO = manureType.MgO;
                model.UricAcid = manureType.Uric;
                model.N = manureType.TotalN;
                model.P2O5 = manureType.P2O5;
            }
        }

        (List<FarmManureTypeResponse> farmManureTypeList, error) = await _organicManureLogic.FetchFarmManureTypeByFarmId(model.FarmId ?? 0);
        if ((error == null || string.IsNullOrWhiteSpace(error.Message)) && farmManureTypeList.Count > 0)
        {
            FarmManureTypeResponse? previousFarmManure = farmManureTypeList.FirstOrDefault(x => x.ManureTypeID == reportViewModel?.ManureTypeId);
            FarmManureTypeResponse? currentFarmManure = farmManureTypeList.FirstOrDefault(x => x.ManureTypeID == model.ManureTypeId);
            if (previousFarmManure != null && currentFarmManure == null)
            {
                model.DefaultNutrientValue = Resource.lblYes;
            }

        }

        return error;
    }

    [HttpGet]
    public IActionResult LivestockImportExportDate(Guid? sessionId)
    {
        _logger.LogTrace("Report Controller : LivestockImportExportDate() action called");
        ReportViewModel? model = GetReportDataFromSession(sessionId);
        if (model == null)
        {
            return RedirectToAction(_farmListAction, "Farm", new { sessionId = sessionId });
        }
        try
        {
            BindNMPTFarmIdAndNameForNavigation(model);
            SetReportDataToSession(model);
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in LivestockImportExportDate() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["ErrorOnManureType"] = ex.Message;
            return RedirectToAction(_manureType, new { sessionId = sessionId });
        }
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult LivestockImportExportDate(ReportViewModel model)
    {
        _logger.LogTrace("Report Controller : LivestockImportExportDate() post action called");
        try
        {
            if (model.LivestockImportExportDate == null && model.FarmRB209CountryID != (int)NMP.Commons.Enums.RB209Country.Scotland)
            {
                ModelState.AddModelError(_tempDataLivestockImportExportDate, Resource.MsgEnterADateBeforeContinuing);
            }
            if (model.LivestockImportExportDate != null && model.LivestockImportExportDate.Value.Date.Year != model.Year)
            {

                ModelState.AddModelError(_tempDataLivestockImportExportDate, Resource.lblThisDateIsOutsideTheSelectedCalenderYear);

            }
            BindNMPTFarmIdAndNameForNavigation(model);

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            SetReportDataToSession(model);
            if (model.IsCheckAnswer && (!model.IsManureTypeChange))
            {
                return RedirectToAction(_livestockImportExportCheckAnswerAction, new { sessionId = model.SessionId });
            }
            return RedirectToAction(_livestockQuantity, new { sessionId = model.SessionId });

        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in LivestockImportExportDate() post action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["ErrorOnLivestockImportExportDate"] = ex.Message;
            return View(model);
        }
    }
    [HttpGet]
    public IActionResult LivestockQuantity(Guid? sessionId)
    {
        _logger.LogTrace("Report Controller : LivestockQuantity() action called");
        ReportViewModel? model = GetReportDataFromSession(sessionId);
        if (model == null)
        {
            return RedirectToAction(_farmListAction, "Farm", new { sessionId = sessionId });
        }
        try
        {
            BindNMPTFarmIdAndNameForNavigation(model);
            SetReportDataToSession(model);
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in LivestockQuantity() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["ErrorOnLivestockImportExportDate"] = ex.Message;
            return RedirectToAction(_tempDataLivestockImportExportDate, new { sessionId = sessionId });

        }
        return View(model);
    }
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult LivestockQuantity(ReportViewModel model)
    {
        _logger.LogTrace("Report Controller : LivestockQuantity() post action called");
        try
        {
            if (ModelState.TryGetValue(nameof(model.LivestockQuantity), out var entry))
            {
                foreach (var error in entry.Errors
                            .Where(e => e.ErrorMessage.Contains(
                                "is not valid for",
                                StringComparison.OrdinalIgnoreCase))
                            .ToList())
                {
                    entry.Errors.Remove(error);
                    entry.Errors.Add(new ModelError(Resource.MsgEnterAnQuantityBetweenValue));
                }
            }
            if (model.LivestockQuantity == null)
            {
                ModelState.AddModelError(_livestockQuantity, Resource.lblEnterTheAmountYouImportedInTonnes);
            }
            else
            {
                if (model.LivestockQuantity < 1 || model.LivestockQuantity > 999999)
                {
                    ModelState.AddModelError(_livestockQuantity, Resource.MsgEnterAnQuantityBetweenValue);
                }
            }
            BindNMPTFarmIdAndNameForNavigation(model);


            if (!ModelState.IsValid)
            {
                return View(model);
            }

            SetReportDataToSession(model);
            if (model.IsCheckAnswer && (!model.IsManureTypeChange))
            {
                return RedirectToAction(_livestockImportExportCheckAnswerAction, new { sessionId = model.SessionId });
            }
            return RedirectToAction("LivestockDefaultNutrientValue", new { sessionId = model.SessionId });
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in LivestockQuantity() post action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["ErrorOnLivestockQuantity"] = ex.Message;
            return View(model);
        }
    }
    [HttpGet]
    public async Task<IActionResult> UpdateLivestockImportExport(string q, string? r, Guid? sessionId)//q=FarmId, r=success msg
    {
        _logger.LogTrace("Report Controller : UpdateLivestockImportExport({Q},{R}) action called", q, r);
        ReportViewModel model = new ReportViewModel();
        if (!string.IsNullOrWhiteSpace(q))
        {
            if (!string.IsNullOrWhiteSpace(r))
            {
                TempData["succesMsgContent"] = _reportDataProtector.Unprotect(r);
            }
            int decryptedFarmId = Convert.ToInt32(_farmDataProtector.Unprotect(q));
            (FarmResponse? farm, Error? error) = await _farmLogic.FetchFarmByIdAsync(decryptedFarmId);
            if (!string.IsNullOrWhiteSpace(error?.Message))
            {
                TempData[_error] = error.Message;
                return RedirectToAction(_farmSummaryAction, "Farm", new { q = q,sessionId=sessionId    });

            }
            model.FarmName = farm.Name;
            model.FarmId = decryptedFarmId;
            model.EncryptedFarmId = q;
            BindNMPTFarmIdAndNameForNavigation(model);

            model.IsComingFromImportExportOverviewPage = _reportDataProtector.Protect(Resource.lblTrue);
            (List<NutrientsLoadingFarmDetail> nutrientsLoadingFarmDetailList, error) = await _reportLogic.FetchNutrientsLoadingFarmDetailsByFarmId(decryptedFarmId);
            if (!string.IsNullOrWhiteSpace(error?.Message))
            {
                TempData[_error] = error.Message;
                return RedirectToAction(_farmSummaryAction, "Farm", new { q = q,sessionId=sessionId    });
            }
            (bool flowControl, (IActionResult?, ReportViewModel) value) = await BindHarvestYearListForUpdateLivestockImportExport(q, model, decryptedFarmId, nutrientsLoadingFarmDetailList);
            if (!flowControl && value.Item1 != null)
            {
                return value.Item1;
            }
            SetReportDataToSession(model);

            return View(model);
        }

        return RedirectToAction(_farmSummaryAction, "Farm", new { q = q, sessionId = sessionId });
    }

    private async Task<(bool flowControl, (IActionResult?, ReportViewModel) value)> BindHarvestYearListForUpdateLivestockImportExport(string q, ReportViewModel model, int decryptedFarmId, List<NutrientsLoadingFarmDetail> nutrientsLoadingFarmDetailList)
    {
        List<HarvestYear> harvestYearList = new List<HarvestYear>();
        Error? error = null;
        (List<NutrientsLoadingManures> nutrientsLoadingManuresList, error) = await _reportLogic.FetchNutrientsLoadingManuresByFarmId(decryptedFarmId, model.Year ?? 0);
        if (string.IsNullOrWhiteSpace(error?.Message))
        {
            var uniqueYears = nutrientsLoadingFarmDetailList
                .Where(x => x.CalendarYear.HasValue)
                .Select(x => x.CalendarYear.Value)
                .Distinct();

            foreach (var year in uniqueYears)
            {
                DateTime? lastModifyDate = null;
                if (nutrientsLoadingManuresList != null && nutrientsLoadingManuresList.Count > 0)
                {
                    var matchedManures = nutrientsLoadingManuresList
                        .Where(m => m.Year.HasValue && m.Year.Value == year)
                        .ToList();

                    lastModifyDate = matchedManures
                       .Select(m => m.ModifiedOn ?? m.CreatedOn)
                       .OrderByDescending(d => d)
                       .FirstOrDefault();
                }
                harvestYearList.Add(new HarvestYear
                {
                    Year = year,
                    EncryptedYear = _farmDataProtector.Protect(year.ToString()),
                    LastModifiedOn = lastModifyDate
                });
            }
            if (harvestYearList.Count > 0)
            {
                harvestYearList = harvestYearList.OrderBy(x => x.Year).ToList();
                model.HarvestYear = harvestYearList;
            }
        }
        else
        {
            TempData[_error] = error.Message;
            return (flowControl: false, value: (RedirectToAction(_farmSummaryAction, "Farm", new { q = q, sessionId = model.SessionId  }), model));
        }

        return (flowControl: true, value: (null, model));
    }

    private async Task<List<FarmManureTypeResponse>> GetFarmManureList(int? farmId)
    {
        var (list, error) = await _organicManureLogic.FetchFarmManureTypeByFarmId(farmId ?? 0);
        return (error == null || string.IsNullOrWhiteSpace(error.Message)) ? list : new List<FarmManureTypeResponse>();
    }

    private async Task<ManureType?> GetManureType(int? manureTypeId)
    {
        if (!manureTypeId.HasValue) return null;

        var (manureType, error) = await _mannerLogic.FetchManureTypeByManureTypeId(manureTypeId.Value);
        return (error == null || string.IsNullOrWhiteSpace(error.Message)) ? manureType : null;
    }

    private static void ApplyFarmManure(ReportViewModel model, FarmManureTypeResponse farmManure, bool setDate = false)
    {
        MapFarmManureValues(model, farmManure);

        if (setDate)
        {
            model.DefaultFarmManureValueDate = farmManure.ModifiedOn ?? farmManure.CreatedOn;
        }
    }

    private static void ResetNutrients(ReportViewModel model)
    {
        model.DryMatterPercent = null;
        model.N = null;
        model.P2O5 = null;
        model.NH4N = null;
        model.UricAcid = null;
        model.SO3 = null;
        model.K2O = null;
        model.MgO = null;
        model.NO3N = null;
    }

    private static void BindFromManureType(ReportViewModel model)
    {
        if (model.ManureType == null) return;

        model.DryMatterPercent = model.ManureType.DryMatter;
        model.N = model.ManureType.TotalN;
        model.P2O5 = model.ManureType.P2O5;
        model.NH4N = model.ManureType.NH4N;
        model.UricAcid = model.ManureType.Uric;
        model.SO3 = model.ManureType.SO3;
        model.K2O = model.ManureType.K2O;
        model.MgO = model.ManureType.MgO;
        model.NO3N = model.ManureType.NO3N;
    }

    private void HandleViewBagOptions(ReportViewModel model, FarmManureTypeResponse farmManure)
    {
        if ((!string.IsNullOrWhiteSpace(model.DefaultNutrientValue) &&
             model.DefaultNutrientValue == Resource.lblYesUseTheseValues) ||
            (model.IsThisDefaultValueOfRB209 != null && !model.IsThisDefaultValueOfRB209.Value))
        {
            ViewBag.FarmManureApiOption = Resource.lblTrue;
            ApplyFarmManure(model, farmManure, true);
        }
        else if ((!string.IsNullOrWhiteSpace(model.DefaultNutrientValue) &&
                  model.DefaultNutrientValue == Resource.lblYesUseTheseStandardNutrientValues) ||
                 (model.IsThisDefaultValueOfRB209 != null && model.IsThisDefaultValueOfRB209.Value))
        {
            ViewBag.FarmManureApiOption = null;
            ViewBag.RB209ApiOption = Resource.lblTrue;

            if (farmManure != null)
            {
                model.DefaultFarmManureValueDate = farmManure.ModifiedOn ?? farmManure.CreatedOn;
            }
        }
    }
    private void BindDataForLivestockDefaultNutrientValue(ReportViewModel model, FarmManureTypeResponse? farmManure)
    {
        if (model.IsDefaultValueChange)
        {
            model.IsDefaultValueChange = false;

            if (farmManure != null)
            {
                ApplyFarmManure(model, farmManure);
                ViewBag.FarmManureApiOption = Resource.lblTrue;
            }
        }
        else if (farmManure != null)
        {
            model.DefaultFarmManureValueDate = farmManure.ModifiedOn ?? farmManure.CreatedOn;
            ViewBag.FarmManureApiOption = Resource.lblTrue;
            HandleViewBagOptions(model, farmManure);
        }
    }

    [HttpGet]
    public async Task<IActionResult> LivestockDefaultNutrientValue(Guid? sessionId)
    {
        _logger.LogTrace("Report Controller : LivestockDefaultNutrientValue() action called");

        var model = GetReportDataFromSession(sessionId);
        if (model == null)
            return RedirectToAction(_farmListAction, "Farm", new { sessionId = sessionId });

        BindNMPTFarmIdAndNameForNavigation(model);
        try
        {

            var farmManureList = await GetFarmManureList(model.FarmId);
            var manureType = await GetManureType(model.ManureTypeId);
            var farmManure = farmManureList
                   .FirstOrDefault(x => x.ManureTypeID == model.ManureTypeId);
            if (manureType != null)
                model.ManureType = manureType;

            bool isOther = model.ManureTypeId == (int)NMP.Commons.Enums.ManureTypes.OtherLiquidMaterials
                        || model.ManureTypeId == (int)NMP.Commons.Enums.ManureTypes.OtherSolidMaterials;

            (bool flowControl, IActionResult value) = BindDefaultNutrientValuesForGetMethod(model, farmManure, isOther);
            if (!flowControl)
            {
                return value;
            }

            model.IsDefaultNutrient = true;
            SetReportDataToSession(model);
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Exception in LivestockDefaultNutrientValue GET");
            TempData["ErrorOnLivestockQuantity"] = ex.Message;
            return RedirectToAction(_livestockQuantity, new { sessionId = sessionId });
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> LivestockDefaultNutrientValue(ReportViewModel model)
    {
        _logger.LogTrace($"Livestock Manure Controller : LivestockDefaultNutrientValue() post action called");

        if (model.DefaultNutrientValue == null)
        {
            ModelState.AddModelError("DefaultNutrientValue", Resource.MsgSelectAnOptionBeforeContinuing);
        }

        var farmManureList = await GetFarmManureList(model.FarmId);
        bool flowControl = false;
        IActionResult? value = null;
        BindNMPTFarmIdAndNameForNavigation(model);
        if (!ModelState.IsValid)
        {
            var manureType = await GetManureType(model.ManureTypeId);
            if (manureType != null)
                model.ManureType = manureType;

            bool isOther = model.ManureTypeId == (int)NMP.Commons.Enums.ManureTypes.OtherLiquidMaterials
                        || model.ManureTypeId == (int)NMP.Commons.Enums.ManureTypes.OtherSolidMaterials;

            (flowControl, value) = BindViewBegForLivestockDefaultNutrient(model, farmManureList, isOther);
            if (!flowControl)
            {
                return value;
            }

            SetReportDataToSession(model);
            return View(model);
        }

        // ✅ Manual entry
        if (model.DefaultNutrientValue == Resource.lblIwantToEnterARecentOrganicMaterialAnalysis)
        {
            if (model.DryMatterPercent == null)
                BindFromManureType(model);

            SetReportDataToSession(model);
            return RedirectToAction(_livestockManualNutrientValue, new { sessionId = model.SessionId });
        }

        // ✅ Reset nutrients
        ResetNutrients(model);

        ReportViewModel? reportViewModel = GetReportDataFromSession(model.SessionId);
        var farmManure = farmManureList
                   .FirstOrDefault(x => x.ManureTypeID == model.ManureTypeId);
        (flowControl, value) = await BindIsThisDefaultValueOfRB209ForDefaultNutrientValues(model, farmManure, reportViewModel);
        if (!flowControl && value != null)
        {
            return value;
        }

        SetReportDataToSession(model);

        if (model.IsCheckAnswer)
            return RedirectToAction(_livestockImportExportCheckAnswerAction, new { sessionId = model.SessionId });

        return RedirectToAction("LivestockReceiver", new { sessionId = model.SessionId });
    }
    private (bool flowControl, IActionResult value) BindDefaultNutrientValuesForGetMethod(ReportViewModel model, FarmManureTypeResponse? farmManure, bool isOther)
    {
        if (isOther)
        {
            bool isOtherGroup = model.ManureGroupIdForFilter == (int)NMP.Commons.Enums.ManureTypes.OtherLiquidMaterials
                             || model.ManureGroupIdForFilter == (int)NMP.Commons.Enums.ManureTypes.OtherSolidMaterials;

            if (!isOtherGroup)
            {
                model.DefaultNutrientValue = Resource.lblIwantToEnterARecentOrganicMaterialAnalysis;
                SetReportDataToSession(model);
                return (flowControl: false, value: RedirectToAction(_livestockManualNutrientValue, new { sessionId = model.SessionId }));
            }

            if (farmManure != null)
                ApplyFarmManure(model, farmManure);
            else
                model.DefaultFarmManureValueDate = null;
        }
        else
        {

            if (farmManure != null)
            {
                BindDataForLivestockDefaultNutrientValue(model, farmManure);
            }
        }

        return (flowControl: true, value: null);
    }

    private (bool flowControl, IActionResult value) BindViewBegForLivestockDefaultNutrient(ReportViewModel model, List<FarmManureTypeResponse> farmManureList, bool isOther)
    {
        if (isOther)
        {
            (bool flowControl, IActionResult value) = BindDefaultNutrientValuesIfOther(model, farmManureList);
            if (!flowControl)
            {
                return (flowControl: false, value: value);
            }
        }
        else if (farmManureList.Any())
        {
            var farmManure = farmManureList
                .FirstOrDefault(x => x.ManureTypeID == model.ManureTypeId);

            if (string.IsNullOrWhiteSpace(model.DefaultNutrientValue) ||
                model.DefaultNutrientValue == Resource.lblYes)
            {
                if (farmManure != null)
                {
                    ApplyFarmManure(model, farmManure);
                    ViewBag.FarmManureApiOption = Resource.lblTrue;
                }
            }
            else if (farmManure != null)
            {
                HandleViewBagOptions(model, farmManure);
            }
        }

        return (flowControl: true, value: null);
    }
    private (bool flowControl, IActionResult? value) BindDataIfWeSelectDefaultValueOption(ReportViewModel model, FarmManureTypeResponse? farmManure, ReportViewModel reportViewModel)
    {
        if (farmManure != null)
        {
            model.ManureType.DryMatter = farmManure.DryMatter;
            model.ManureType.TotalN = farmManure.TotalN;
            model.ManureType.NH4N = farmManure.NH4N;
            model.ManureType.Uric = farmManure.Uric;
            model.ManureType.NO3N = farmManure.NO3N;
            model.ManureType.P2O5 = farmManure.P2O5;
            model.ManureType.K2O = farmManure.K2O;
            model.ManureType.SO3 = farmManure.SO3;
            model.ManureType.MgO = farmManure.MgO;
        }

        model.IsThisDefaultValueOfRB209 = false;
        var isFarmManureValue =
    model.DefaultNutrientValue == Resource.lblYesUseTheseValues;

        var hasDefaultValueChanged =
            reportViewModel.DefaultNutrientValue != model.DefaultNutrientValue;
        if (hasDefaultValueChanged && isFarmManureValue)
        {
            if (farmManure != null)
            {
                ViewBag.FarmManureApiOption = Resource.lblTrue;
            }

            SetReportDataToSession(model);
            var isAllowedValue =
        reportViewModel.DefaultNutrientValue != Resource.lblIwantToEnterARecentOrganicMaterialAnalysis || reportViewModel.DefaultNutrientValue != Resource.lblYesUseTheseStandardNutrientValues;

            if (isAllowedValue && model.DefaultNutrientValue == Resource.lblYesUseTheseValues)
            {
                return (flowControl: false, value: View(model));
            }

            return (flowControl: true, value: null);
        }

        return (flowControl: true, value: null);
    }
    private async Task<(bool flowControl, IActionResult? value)> ProcessNutrientValueOptionAsync(ReportViewModel model, FarmManureTypeResponse? farmManure, ReportViewModel reportViewModel)
    {
        bool flowControl = false; IActionResult? value = null;
        bool isValueDefault = model.DefaultNutrientValue == Resource.lblYesUseTheseValues || model.DefaultNutrientValue == Resource.lblYes;
        if (isValueDefault)
        {
            (flowControl, value) = BindDataIfWeSelectDefaultValueOption(model, farmManure, reportViewModel);
            if (!flowControl && value != null)
            {
                return (flowControl: false, value: value);
            }
        }
        else
        {
            model.ManureType = await GetManureType(model.ManureTypeId.Value);


            model.IsThisDefaultValueOfRB209 = true;

            var isCurrentStandardNutrientValue =
                model.DefaultNutrientValue == Resource.lblYesUseTheseStandardNutrientValues;

            var isPreviousStandardNutrientValue =
                reportViewModel.DefaultNutrientValue == Resource.lblYesUseTheseStandardNutrientValues;


            (flowControl, value) = BindViewBegRB209ApiOptionForProcessNutrient(model, reportViewModel, isCurrentStandardNutrientValue, isPreviousStandardNutrientValue);
            if (!flowControl && value != null)
            {
                return (flowControl: false, value: value);
            }
        }

        return (flowControl: true, value: null);
    }

    private (bool flowControl, IActionResult? value) BindViewBegRB209ApiOptionForProcessNutrient(ReportViewModel model, ReportViewModel reportViewModel, bool isCurrentStandardNutrientValue, bool isPreviousStandardNutrientValue)
    {
        if (reportViewModel.DefaultNutrientValue != model.DefaultNutrientValue && isCurrentStandardNutrientValue)
        {
            ViewBag.RB209ApiOption = Resource.lblTrue;
            SetReportDataToSession(model);

            if (reportViewModel.DefaultNutrientValue != model.DefaultNutrientValue && (reportViewModel.DefaultNutrientValue != Resource.lblIwantToEnterARecentOrganicMaterialAnalysis || reportViewModel.DefaultNutrientValue != Resource.lblYesUseTheseValues)
                   && model.DefaultNutrientValue == Resource.lblYesUseTheseStandardNutrientValues)
            {
                return (flowControl: false, value: View(model));
            }
        }

        if (isCurrentStandardNutrientValue && isPreviousStandardNutrientValue)
        {
            ViewBag.RB209ApiOption = Resource.lblTrue;
        }

        return (flowControl: true, value: default);
    }

    private async Task<(bool flowControl, IActionResult? value)> BindIsThisDefaultValueOfRB209ForDefaultNutrientValues(ReportViewModel model, FarmManureTypeResponse farmManure, ReportViewModel reportViewModel)
    {
        bool flowControl = false;
        IActionResult? value = null;
        if (!string.IsNullOrWhiteSpace(reportViewModel?.DefaultNutrientValue))
        {
            (flowControl, value) = await ProcessNutrientValueOptionAsync(model, farmManure, reportViewModel);
            if (!flowControl && value != null)
            {
                return (flowControl: false, value: value);
            }
        }
        else
        {
            return await RedirectForDefaultNutrientValueForIstTime(model, farmManure, value);
        }

        return (flowControl: true, value: null);
    }

    private async Task<(bool flowControl, IActionResult? value)> RedirectForDefaultNutrientValueForIstTime(ReportViewModel model, FarmManureTypeResponse farmManure, IActionResult? value)
    {
        bool isValueDefault = model.DefaultNutrientValue == Resource.lblYesUseTheseValues || model.DefaultNutrientValue == Resource.lblYes;
        if (isValueDefault)
        {
            return RedirectIfValuesAreRb209(model, farmManure, value);
        }
        else
        {
            await BindDataIfUserSelectFarmManureValues(model);
            return (flowControl: false, value: View(model));
        }
    }

    private async Task BindDataIfUserSelectFarmManureValues(ReportViewModel model)
    {
        var manureType = await GetManureType(model.ManureTypeId);
        if (manureType != null)
            model.ManureType = manureType;

        model.IsThisDefaultValueOfRB209 = true;
        ViewBag.RB209ApiOption = Resource.lblTrue;
        SetReportDataToSession(model);
    }

    private (bool flowControl, IActionResult? value) RedirectIfValuesAreRb209(ReportViewModel model, FarmManureTypeResponse farmManure, IActionResult? value)
    {
        if (farmManure != null)
            ApplyFarmManure(model, farmManure);

        model.IsThisDefaultValueOfRB209 = false;
        ViewBag.FarmManureApiOption = Resource.lblTrue;
        return (flowControl: false, value: value);
    }

    private static void ApplyFarmManureValues(OrganicManureViewModel model, FarmManureTypeResponse farmManure)
    {
        if (model.ManureType == null || farmManure == null)
        {
            return;
        }
        model.ManureType.DryMatter = farmManure.DryMatter;
        model.ManureType.TotalN = farmManure.TotalN;
        model.ManureType.NH4N = farmManure.NH4N;
        model.ManureType.Uric = farmManure.Uric;
        model.ManureType.NO3N = farmManure.NO3N;
        model.ManureType.P2O5 = farmManure.P2O5;
        model.ManureType.K2O = farmManure.K2O;
        model.ManureType.SO3 = farmManure.SO3;
        model.ManureType.MgO = farmManure.MgO;
        model.DefaultFarmManureValueDate = farmManure.ModifiedOn ?? farmManure.CreatedOn;
    }
    private void ViewBagForDefaultOrStandardValue(OrganicManureViewModel model, FarmManureTypeResponse? farmManure)
    {
        bool isOptionIsYesUseTheseValues = (!string.IsNullOrWhiteSpace(model.DefaultNutrientValue) && model.DefaultNutrientValue == Resource.lblYesUseTheseValues);
        bool isOptionUseTheseStandardNutrientValues = (!string.IsNullOrWhiteSpace(model.DefaultNutrientValue) && model.DefaultNutrientValue == Resource.lblYesUseTheseStandardNutrientValues);
        if (isOptionIsYesUseTheseValues || (model.IsThisDefaultValueOfRB209 != null && (!model.IsThisDefaultValueOfRB209.Value)))
        {
            BindFarmManureValuesForPost(model, farmManure);
        }
        else if (isOptionUseTheseStandardNutrientValues || (model.IsThisDefaultValueOfRB209 != null && (model.IsThisDefaultValueOfRB209.Value)))
        {
            ViewBag.FarmManureApiOption = null;
            ViewBag.RB209ApiOption = Resource.lblTrue;
        }
    }

    private void BindFarmManureValuesForPost(OrganicManureViewModel model, FarmManureTypeResponse? farmManure)
    {
        ViewBag.FarmManureApiOption = Resource.lblTrue;
        ApplyFarmManureValues(model, farmManure);
    }

    private static (bool flowControl, IActionResult value) BindDefaultNutrientValuesIfOther(ReportViewModel model, List<FarmManureTypeResponse> farmManureList)
    {
        bool isOtherGroup = model.ManureGroupIdForFilter == (int)NMP.Commons.Enums.ManureTypes.OtherLiquidMaterials
                         || model.ManureGroupIdForFilter == (int)NMP.Commons.Enums.ManureTypes.OtherSolidMaterials;

        if (isOtherGroup)
        {
            var farmManure = farmManureList
                .FirstOrDefault(x => x.ManureTypeID == model.ManureGroupIdForFilter);

            if (farmManure == null)
                return (flowControl: false, value: Functions.RedirectToErrorHandler((int)HttpStatusCode.Conflict));

            ApplyFarmManure(model, farmManure);
            model.IsDefaultNutrient = true;
        }
        else
        {
            model.DefaultNutrientValue = Resource.lblIwantToEnterARecentOrganicMaterialAnalysis;
        }

        return (flowControl: true, value: null);
    }

    [HttpGet]
    public IActionResult LivestockManualNutrientValue(Guid? sessionId)
    {
        _logger.LogTrace($"Organic Manure Controller : LivestockManualNutrientValue() post action called");
        ReportViewModel? model = GetReportDataFromSession(sessionId);
        if (model == null)
        {
            return RedirectToAction(_farmListAction, "Farm", new { sessionId = sessionId });
        }
        BindNMPTFarmIdAndNameForNavigation(model);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult LivestockManualNutrientValue(ReportViewModel model)
    {
        _logger.LogTrace($"Organic Manure Controller : LivestockManualNutrientValue() post action called");
        try
        {
            ValidatePropertiesForManualNutrientValue();
            ValidateManualNutrientValuesIfNull(model);

            ValidateManualNutrientMinMaxValues(model);

            decimal totalNutrient =
                (model.DryMatterPercent ?? 0) +
                (model.N ?? 0) +
                (model.NH4N ?? 0) +
                (model.UricAcid ?? 0) +
                (model.NO3N ?? 0) +
                (model.P2O5 ?? 0) +
                (model.K2O ?? 0) +
                (model.MgO ?? 0) +
                (model.SO3 ?? 0);

            if (totalNutrient <= 0)
            {
                ModelState.AddModelError("ManureTypeId", Resource.MsgEnterAtLeastOneValue);
            }
            BindNMPTFarmIdAndNameForNavigation(model);


            if (!ModelState.IsValid)
            {
                return View(model);
            }

            SetReportDataToSession(model);

            if (model.IsCheckAnswer)
            {
                return RedirectToAction(_livestockImportExportCheckAnswerAction, new { sessionId = model.SessionId });
            }
            return RedirectToAction("LivestockReceiver", new { sessionId = model.SessionId });
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in LivestockManualNutrientValue() post action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["ErrorOnLivestockManualNutrientValue"] = ex.Message;
            return View(model);
        }
    }

    private void ValidateManualNutrientMinMaxValues(ReportViewModel model)
    {
        if (model.DryMatterPercent != null)
        {
            ValidateDryMatter(model);
        }

        if (model.N != null && (model.N < 0 || model.N > 297))
        {
            ModelState.AddModelError("N", string.Format(Resource.MsgMinMaxValidation, Resource.lblTotalNitrogenN, 297));
        }

        if (model.NH4N != null && (model.NH4N < 0 || model.NH4N > 99))
        {
            ModelState.AddModelError("NH4N", string.Format(Resource.MsgMinMaxValidation, Resource.lblAmmonium, 99));
        }

        if (model.UricAcid != null && (model.UricAcid < 0 || model.UricAcid > 99))
        {
            ModelState.AddModelError(_uricAcid, string.Format(Resource.MsgMinMaxValidation, Resource.lblUricAcid, 99));
        }

        if (model.NO3N != null && (model.NO3N < 0 || model.NO3N > 99))
        {
            ModelState.AddModelError("NO3N", string.Format(Resource.MsgMinMaxValidation, Resource.lblNitrate, 99));
        }

        ValidateP2O5K2OMgOSO3(model);
    }

    private void ValidateDryMatter(ReportViewModel model)
    {
        if (model.ManureTypeId == (int)NMP.Commons.Enums.ManureTypes.PigSlurry ||
            model.ManureTypeId == (int)NMP.Commons.Enums.ManureTypes.CattleSlurry)
        {
            if (model.DryMatterPercent < 0 || model.DryMatterPercent > 25)
            {
                ModelState.AddModelError(_dryMatterPercent, string.Format(Resource.MsgMinMaxValidation, Resource.lblDryMatter.ToLower(), 25));
            }
        }
        else
        {
            if (model.DryMatterPercent < 0 || model.DryMatterPercent > 99)
            {
                ModelState.AddModelError(_dryMatterPercent, string.Format(Resource.MsgMinMaxValidation, Resource.lblDryMatter, 99));
            }
        }
    }

    private void ValidateP2O5K2OMgOSO3(ReportViewModel model)
    {

        ValidatePercentageField(model.P2O5, nameof(model.P2O5), Resource.lblPhosphateP2O5);
        ValidatePercentageField(model.K2O, nameof(model.K2O), Resource.lblPotashK2O);
        ValidatePercentageField(model.MgO, nameof(model.MgO), Resource.lblMagnesiumMgO);
        ValidatePercentageField(model.SO3, nameof(model.SO3), Resource.lblSulphurSO3);
    }

    private void ValidatePercentageField(decimal? value, string fieldName, string displayName, int maxValue = 99)
    {
        if (value != null && (value < 0 || value > maxValue))
        {
            ModelState.AddModelError(fieldName,
                string.Format(Resource.MsgMinMaxValidation, displayName, maxValue));
        }
    }

    private void ValidateManualNutrientValuesIfNull(ReportViewModel model)
    {
        if (model.DryMatterPercent == null)
        {
            ModelState.AddModelError(_dryMatterPercent, string.Format(Resource.MsgEnterTheValueBeforeContinuing, Resource.lblDryMatter.ToLower()));
        }
        if (model.N == null)
        {
            ModelState.AddModelError("N", string.Format(Resource.MsgEnterTheValueBeforeContinuing, Resource.lblTotalNitrogen.ToLower()));
        }
        if (model.NH4N == null)
        {
            ModelState.AddModelError("NH4N", string.Format(Resource.MsgEnterTheValueBeforeContinuing, Resource.lblAmmoniumForError));
        }
        if (model.UricAcid == null)
        {
            ModelState.AddModelError(_uricAcid, string.Format(Resource.MsgEnterTheValueBeforeContinuing, Resource.MsgUricAcid));
        }
        if (model.NO3N == null)
        {
            ModelState.AddModelError("NO3N", string.Format(Resource.MsgEnterTheValueBeforeContinuing, Resource.lblNitrateForErrorMsg));
        }
        if (model.P2O5 == null)
        {
            ModelState.AddModelError("P2O5", string.Format(Resource.MsgEnterTheValueBeforeContinuing, Resource.lblPhosphate.ToLower()));
        }
        if (model.K2O == null)
        {
            ModelState.AddModelError("K2O", string.Format(Resource.MsgEnterTheValueBeforeContinuing, Resource.lblPotash.ToLower()));
        }
        if (model.SO3 == null)
        {
            ModelState.AddModelError("SO3", string.Format(Resource.MsgEnterTheValueBeforeContinuing, Resource.lblSulphur.ToLower()));
        }
        if (model.MgO == null)
        {
            ModelState.AddModelError("MgO", string.Format(Resource.MsgEnterTheValueBeforeContinuing, Resource.lblMagnesiumMgO.ToLower()));
        }

        if (model.N != null && model.NH4N != null && model.UricAcid != null && model.NO3N != null)
        {
            decimal totalValue = model.NH4N.Value + model.UricAcid.Value + model.NO3N.Value;
            if (model.N < totalValue)
            {
                ModelState.AddModelError("N", Resource.lblTotalNitrogenMustBeGreaterOrEqualToAmmoniumUricacidNitrate);
            }
        }
    }

    private void ValidatePropertiesForManualNutrientValue()
    {
        if ((!ModelState.IsValid) && ModelState.ContainsKey(_dryMatterPercent))
        {
            var dryMatterPercentError = ModelState[_dryMatterPercent]?.Errors.Count > 0 ?
                            ModelState[_dryMatterPercent]?.Errors[0].ErrorMessage.ToString() : null;

            if (dryMatterPercentError != null && dryMatterPercentError.Equals(string.Format(Resource.lblEnterNumericValue, ModelState[_dryMatterPercent]?.RawValue, Resource.lblDryMatterPercent)))
            {
                ModelState[_dryMatterPercent]?.Errors.Clear();
                ModelState[_dryMatterPercent]?.Errors.Add(string.Format(Resource.MsgEnterDataOnlyInNumber, Resource.lblDryMatter));
            }
        }
        ValidateNNh4n();
        if ((!ModelState.IsValid) && ModelState.ContainsKey("NO3N"))
        {
            var nitrogenError = ModelState["NO3N"]?.Errors.Count > 0 ?
                            ModelState["NO3N"]?.Errors[0].ErrorMessage.ToString() : null;

            if (nitrogenError != null && nitrogenError.Equals(string.Format(Resource.lblEnterNumericValue, ModelState["NO3N"]?.RawValue, Resource.lblNO3N)))
            {
                ModelState["NO3N"]?.Errors.Clear();
                ModelState["NO3N"]?.Errors.Add(string.Format(Resource.MsgEnterDataOnlyInNumber, Resource.lblNitrogen));
            }
        }
        ValidateP2o5K2oAndSo3();
        ValidateMgo();
    }

    private void ValidateMgo()
    {
        if ((!ModelState.IsValid) && ModelState.ContainsKey("MgO"))
        {
            var totalMagnesiumOxideError = ModelState["MgO"]?.Errors.Count > 0 ?
                            ModelState["MgO"]?.Errors[0].ErrorMessage.ToString() : null;

            if (totalMagnesiumOxideError != null && totalMagnesiumOxideError.Equals(string.Format(Resource.lblEnterNumericValue, ModelState["MgO"].RawValue, Resource.lblMgO)))
            {
                ModelState["MgO"]?.Errors.Clear();
                ModelState["MgO"]?.Errors.Add(string.Format(Resource.MsgEnterDataOnlyInNumber, Resource.lblMagnesiumMgO));
            }
        }
    }

    private void ValidateP2o5K2oAndSo3()
    {
        if ((!ModelState.IsValid) && ModelState.ContainsKey("P2O5"))
        {
            var totalPhosphateError = ModelState["P2O5"]?.Errors.Count > 0 ?
                            ModelState["P2O5"]?.Errors[0].ErrorMessage.ToString() : null;

            if (totalPhosphateError != null && totalPhosphateError.Equals(string.Format(Resource.lblEnterNumericValue, ModelState["P2O5"]?.RawValue, Resource.lblP2O5)))
            {
                ModelState["P2O5"]?.Errors.Clear();
                ModelState["P2O5"]?.Errors.Add(string.Format(Resource.MsgEnterDataOnlyInNumber, Resource.lblTotalPhosphate));
            }
        }
        if ((!ModelState.IsValid) && ModelState.ContainsKey("K2O"))
        {
            var totalPotassiumError = ModelState["K2O"]?.Errors.Count > 0 ?
                            ModelState["K2O"]?.Errors[0].ErrorMessage.ToString() : null;

            if (totalPotassiumError != null && totalPotassiumError.Equals(string.Format(Resource.lblEnterNumericValue, ModelState["K2O"]?.RawValue, Resource.lblK2O)))
            {
                ModelState["K2O"]?.Errors.Clear();
                ModelState["K2O"]?.Errors.Add(string.Format(Resource.MsgEnterDataOnlyInNumber, Resource.lblTotalPotassium));
            }
        }
        ValidateSO3();
    }

    private void ValidateSO3()
    {
        if ((!ModelState.IsValid) && ModelState.ContainsKey("SO3"))
        {
            var sulphurSO3Error = ModelState["SO3"]?.Errors.Count > 0 ?
                            ModelState["SO3"]?.Errors[0].ErrorMessage.ToString() : null;

            if (sulphurSO3Error != null && sulphurSO3Error.Equals(string.Format(Resource.lblEnterNumericValue, ModelState["SO3"]?.RawValue, Resource.lblSO3)))
            {
                ModelState["SO3"]?.Errors.Clear();
                ModelState["SO3"]?.Errors.Add(string.Format(Resource.MsgEnterDataOnlyInNumber, Resource.lblTotalSulphur));
            }
        }
    }

    private void ValidateNNh4n()
    {
        if ((!ModelState.IsValid) && ModelState.ContainsKey("N"))
        {
            var totalNitrogenError = ModelState["N"]?.Errors.Count > 0 ?
                            ModelState["N"]?.Errors[0].ErrorMessage.ToString() : null;

            if (totalNitrogenError != null && totalNitrogenError.Equals(string.Format(Resource.lblEnterNumericValue, ModelState["N"]?.RawValue, Resource.lblN)))
            {
                ModelState["N"]?.Errors.Clear();
                ModelState["N"]?.Errors.Add(string.Format(Resource.MsgEnterDataOnlyInNumber, Resource.lblTotalNitrogen));
            }
        }
        if ((!ModelState.IsValid) && ModelState.ContainsKey("NH4N"))
        {
            var ammoniumError = ModelState["NH4N"]?.Errors.Count > 0 ?
                            ModelState["NH4N"]?.Errors[0].ErrorMessage.ToString() : null;

            if (ammoniumError != null && ammoniumError.Equals(string.Format(Resource.lblEnterNumericValue, ModelState["NH4N"]?.RawValue, Resource.lblNH4N)))
            {
                ModelState["NH4N"]?.Errors.Clear();
                ModelState["NH4N"]?.Errors.Add(string.Format(Resource.MsgEnterDataOnlyInNumber, Resource.lblAmmonium));
            }
        }
        ValidateUricAcid();
    }

    private void ValidateUricAcid()
    {
        if ((!ModelState.IsValid) && ModelState.ContainsKey(_uricAcid))
        {
            var uricAcidError = ModelState[_uricAcid]?.Errors.Count > 0 ?
                            ModelState[_uricAcid]?.Errors[0].ErrorMessage.ToString() : null;

            if (uricAcidError != null && uricAcidError.Equals(string.Format(Resource.lblEnterNumericValue, ModelState[_uricAcid]?.RawValue, Resource.lblUricAcidForError)))
            {
                ModelState[_uricAcid]?.Errors.Clear();
                ModelState[_uricAcid]?.Errors.Add(string.Format(Resource.MsgEnterDataOnlyInNumber, Resource.lblUricAcid));
            }
        }
    }

    [HttpGet]
    public IActionResult LivestockReceiver(Guid? sessionId)
    {
        _logger.LogTrace("Report Controller : LivestockReceiver() action called");
        ReportViewModel? model = GetReportDataFromSession(sessionId);
        if (model == null)
        {
            return RedirectToAction(_farmListAction, "Farm", new { sessionId = sessionId });
        }
        try
        {
            BindNMPTFarmIdAndNameForNavigation(model);
            SetReportDataToSession(model);
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in LivestockReceiver() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            if (!string.IsNullOrWhiteSpace(model.DefaultNutrientValue) && (model.DefaultNutrientValue == Resource.lblIwantToEnterARecentOrganicMaterialAnalysis))
            {
                TempData["ErrorOnLivestockManualNutrientValue"] = ex.Message;
                return RedirectToAction(_livestockManualNutrientValue, new { sessionId = sessionId });
            }
            else
            {

                TempData["ErrorOnLivestockDefaultNutrientValue"] = ex.Message;
                return RedirectToAction("LivestockDefaultNutrientValue", new { sessionId = sessionId });
            }
        }
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult LivestockReceiver(ReportViewModel model)
    {
        _logger.LogTrace($"Report Controller : LivestockReceiver() post action called");
        if (string.IsNullOrEmpty(model.ReceiverName))
        {
            ModelState.AddModelError("ReceiverName", string.Format(Resource.MsgEnterTheNameOfThePersonOrOrganisationYouAreFrom, model.ImportExport == (int)NMP.Commons.Enums.ImportExport.Import ?
                Resource.lblImporting : Resource.lblExporting));
        }

        if (!string.IsNullOrWhiteSpace(model.Address1) && model.Address1.Length > 50)
        {
            ModelState.AddModelError("Address1", string.Format(Resource.lblModelPropertyCannotBeLongerThanNumberCharacters, Resource.lblAddressLine1, 50));
        }
        if (!string.IsNullOrWhiteSpace(model.Address2) && model.Address2.Length > 50)
        {
            ModelState.AddModelError("Address2", string.Format(Resource.lblModelPropertyCannotBeLongerThanNumberCharacters, Resource.lblAddressLine2ForErrorMsg, 50));
        }
        if (!string.IsNullOrWhiteSpace(model.Address3) && model.Address3.Length > 50)
        {
            ModelState.AddModelError("Address3", string.Format(Resource.lblModelPropertyCannotBeLongerThanNumberCharacters, Resource.lblTownOrCity, 50));
        }
        if (!string.IsNullOrWhiteSpace(model.Address4) && model.Address4.Length > 50)
        {
            ModelState.AddModelError("Address4", string.Format(Resource.lblModelPropertyCannotBeLongerThanNumberCharacters, Resource.lblCounty, 50));
        }
        BindNMPTFarmIdAndNameForNavigation(model);
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        SetReportDataToSession(model);
        if (model.IsCheckAnswer)
        {
            return RedirectToAction(_livestockImportExportCheckAnswerAction, new { sessionId = model.SessionId });
        }
        return RedirectToAction("LivestockComment", new { sessionId = model.SessionId });
    }
    [HttpGet]
    public IActionResult LivestockComment(Guid? sessionId)
    {
        _logger.LogTrace("Report Controller : LivestockComment() action called");
        ReportViewModel? model = GetReportDataFromSession(sessionId);
        if (model == null)
        {
            return RedirectToAction(_farmListAction, "Farm", new { sessionId = sessionId });
        }
        try
        {
            BindNMPTFarmIdAndNameForNavigation(model);
            SetReportDataToSession(model);
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in LivestockComment() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);

            TempData["ErrorOnLivestockReceiver"] = ex.Message;
            return RedirectToAction("LivestockReceiver", new { sessionId = sessionId });

        }
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult LivestockComment(ReportViewModel model)
    {   
        _logger.LogTrace($"Report Controller : LivestockComment() post action called");

        if (!string.IsNullOrWhiteSpace(model.Comment) && model.Comment.Length > 100)
        {
            ModelState.AddModelError("Comment", string.Format(Resource.lblModelPropertyCannotBeLongerThanNumberCharacters, Resource.lblComment, 100));
        }
        BindNMPTFarmIdAndNameForNavigation(model);
        if (!ModelState.IsValid)
        {
            return View(model);
        }
        SetReportDataToSession(model);
        return RedirectToAction(_livestockImportExportCheckAnswerAction, new { sessionId = model.SessionId });
    }

    [HttpGet]
    public IActionResult BackLivestockImportExportCheckAnswer(Guid? sessionId)
    {
        _logger.LogTrace("Report Controller : BackLivestockImportExportCheckAnswer() action called");
        ReportViewModel? model = GetReportDataFromSession(sessionId);

        if (model == null)
        {
            return RedirectToAction(_farmListAction, "Farm", new { sessionId = sessionId });
        }
        BindNMPTFarmIdAndNameForNavigation(model);
        try
        {
            model.IsCheckAnswer = false;
            SetReportDataToSession(model);
            if (!string.IsNullOrWhiteSpace(model.EncryptedId))
            {
                return RedirectToAction(_manageImportExportAction, new
                {
                    q = model.EncryptedFarmId,
                    y = model.EncryptedHarvestYear,
                    sessionId=sessionId
                });
            }
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in BackLivestockImportExportCheckAnswer() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["ErrorOnCheckYourAnswers"] = ex.Message;
            return RedirectToAction(_livestockImportExportCheckAnswerAction, new { sessionId = sessionId });
        }
        return RedirectToAction("LivestockComment", new { sessionId = sessionId });
    }



    private void BindViewBegIsDataChangeForImportExport(string? i, ReportViewModel model)
    {
        if (!string.IsNullOrWhiteSpace(i))
        {
            HttpContext?.Session.SetObjectAsJson(_previousSessionName, model);

        }
        var previousModel = HttpContext?.Session.GetObjectFromJson<ReportViewModel>(_previousSessionName);

        bool isDataChanged = false;

        if (previousModel != null)
        {
            string oldJson = JsonConvert.SerializeObject(previousModel);
            string newJson = JsonConvert.SerializeObject(model);

            isDataChanged = !string.Equals(oldJson, newJson, StringComparison.Ordinal);
        }
        ViewBag.IsDataChange = isDataChanged;
    }

    private async Task BindDefaultNutrientForImportExportCheckAnswer(ReportViewModel model, NutrientsLoadingManures nutrientsLoadingManure)
    {
        (List<FarmManureTypeResponse> farmManureTypeResponse, _) = await _organicManureLogic.FetchFarmManureTypeByFarmId(model.FarmId.Value);
        if (farmManureTypeResponse != null && farmManureTypeResponse.Count > 0)
        {
            FarmManureTypeResponse? farmManureType = farmManureTypeResponse.FirstOrDefault(x =>
            x.ManureTypeID == model.ManureTypeId && x.ManureTypeName == model.ManureTypeName);
            if (farmManureType != null)
            {
                bool isDefaultNutrientValue = farmManureType.TotalN == model.N && farmManureType.P2O5 == model.P2O5 &&
                    farmManureType.DryMatter == model.DryMatterPercent && farmManureType.Uric == model.UricAcid &&
                    farmManureType.NH4N == model.NH4N && farmManureType.NO3N == model.NO3N &&
                    farmManureType.SO3 == model.SO3 && farmManureType.K2O == model.K2O &&
                    farmManureType.MgO == model.MgO;
                BindDefaultNutrientValueForFarmManureType(model, nutrientsLoadingManure, farmManureType, isDefaultNutrientValue);
                model.DefaultFarmManureValueDate = farmManureType.ModifiedOn == null ? farmManureType.CreatedOn : farmManureType.ModifiedOn;
            }
            else
            {
                model.DefaultNutrientValue = Resource.lblYes;
            }
        }
        else if (farmManureTypeResponse?.Count == 0)
        {
            model.DefaultNutrientValue = Resource.lblYes;
        }

    }

    private static void BindDefaultNutrientValueForFarmManureType(ReportViewModel model, NutrientsLoadingManures nutrientsLoadingManure, FarmManureTypeResponse farmManureType, bool isDefaultNutrientValue)
    {
        if (model.ManureTypeId != null && (model.ManureTypeId == (int)NMP.Commons.Enums.ManureTypes.OtherLiquidMaterials || model.ManureTypeId == (int)NMP.Commons.Enums.ManureTypes.OtherSolidMaterials) &&
        farmManureType.ManureTypeName.Equals(nutrientsLoadingManure.ManureType))
        {
            if (isDefaultNutrientValue)
            {
                model.DefaultNutrientValue = Resource.lblYes;
            }
        }
        else
        {
            if (isDefaultNutrientValue)
            {

                model.DefaultNutrientValue = Resource.lblYesUseTheseValues;
            }
        }
        if (model.ManureTypeId != null && (model.ManureTypeId == (int)NMP.Commons.Enums.ManureTypes.OtherLiquidMaterials || model.ManureTypeId == (int)NMP.Commons.Enums.ManureTypes.OtherSolidMaterials) &&
           farmManureType.ManureTypeName.Equals(nutrientsLoadingManure.ManureType))
        {
            model.OtherMaterialName = farmManureType.ManureTypeName;
            model.ManureGroupId = nutrientsLoadingManure.ManureTypeID;
            model.ManureGroupIdForFilter = nutrientsLoadingManure.ManureTypeID;
        }
    }

    private async Task<ManureType> BindManureTypeDataForImportExport(ReportViewModel model)
    {
        (ManureType manureType, _) = await _mannerLogic.FetchManureTypeByManureTypeId(model.ManureTypeId.Value);
        if (manureType != null)
        {
            model.IsManureTypeLiquid = manureType.IsLiquid;
            model.ManureGroupId = manureType.ManureGroupId;
            model.ManureGroupIdForFilter = manureType.ManureGroupId;
        }

        return manureType;
    }

    private IActionResult RedirectForImportExportCheckAnswerError(ReportViewModel model, Exception ex)
    {
        if (string.IsNullOrWhiteSpace(model.EncryptedId))
        {
            TempData["ErrorOnLivestockComment"] = ex.Message;
            return RedirectToAction("LivestockComment", new { sessionId = model.SessionId });
        }
        else
        {
            TempData[_tempDataManageImportExportError] = ex.Message;
            return RedirectToAction(_manageImportExportAction, new
            {
                q = model.EncryptedFarmId,
                y = _farmDataProtector.Protect(model.Year.ToString()),
                sessionId = model.SessionId
            });
        }
    }

    private static bool AreStandardNutrientValues(ManureType manureType, ReportViewModel model)
    {
        return manureType.TotalN == model.N &&
               manureType.P2O5 == model.P2O5 &&
               manureType.DryMatter == model.DryMatterPercent &&
               manureType.Uric == model.UricAcid &&
               manureType.NH4N == model.NH4N &&
               manureType.NO3N == model.NO3N &&
               manureType.SO3 == model.SO3 &&
               manureType.K2O == model.K2O &&
               manureType.MgO == model.MgO;
    }

    private IActionResult? SetDefaultNutrientValue(
    ReportViewModel model,
    ManureType? manureType)
    {
        if (!string.IsNullOrWhiteSpace(model.DefaultNutrientValue))
            return null;

        if (manureType == null)
        {
            _logger.LogTrace("Report Controller : LivestockImportExportCheckAnswer() action : ManureType is null");
            return Functions.RedirectToErrorHandler((int)HttpStatusCode.Conflict);
        }

        model.DefaultNutrientValue = AreStandardNutrientValues(manureType, model)
            ? Resource.lblYesUseTheseStandardNutrientValues
            : Resource.lblIwantToEnterARecentOrganicMaterialAnalysis;

        return null;
    }

    [HttpGet]
    public async Task<IActionResult> LivestockImportExportCheckAnswer(string? i, Guid? sessionId)
    {
        _logger.LogTrace("Report Controller : LivestockImportExportCheckAnswer() action called");
        ReportViewModel? model = GetReportDataFromSession(sessionId);

        if (model == null)
        {
            return RedirectToAction(_farmListAction, "Farm", new { sessionId = sessionId });
        }
        BindNMPTFarmIdAndNameForNavigation(model);
        try
        {
            model.IsCheckAnswer = true;
            model.IsManureTypeChange = false;
            model.IsDefaultValueChange = false;
            model.IsCancel = null;
            Error? error = null;

            if (!string.IsNullOrWhiteSpace(i))
            {
                int decryptedId = Convert.ToInt32(_reportDataProtector.Unprotect(i));

                (NutrientsLoadingManures nutrientsLoadingManure, error) = await _reportLogic.FetchNutrientsLoadingManuresByIdAsync(decryptedId);
                if (nutrientsLoadingManure != null)
                {
                    model.ImportExport = (int)Enum.Parse(typeof(NMP.Commons.Enums.ImportExport), nutrientsLoadingManure.ManureLookupType);
                    model.ManureTypeId = nutrientsLoadingManure.ManureTypeID;
                    model.LivestockImportExportDate = nutrientsLoadingManure.ManureDate != null ? nutrientsLoadingManure.ManureDate.Value.ToLocalTime() : null;
                    model.LivestockQuantity = nutrientsLoadingManure.Quantity.Value;
                    model.ReceiverName = nutrientsLoadingManure.FarmName;
                    model.Address1 = nutrientsLoadingManure.Address1;
                    model.Address2 = nutrientsLoadingManure.Address2;
                    model.Address3 = nutrientsLoadingManure.Address3;
                    model.Address4 = nutrientsLoadingManure.Address4;
                    model.Postcode = nutrientsLoadingManure.PostCode;
                    model.Comment = nutrientsLoadingManure.Comments;
                    ManureType manureType = await BindManureTypeDataForImportExport(model);
                    model.ManureTypeName = nutrientsLoadingManure.ManureType;
                    model.EncryptedId = i;
                    model.N = nutrientsLoadingManure.NContent;
                    model.FarmId = nutrientsLoadingManure.FarmID;
                    model.P2O5 = nutrientsLoadingManure.PContent;
                    model.ManureType = new ManureType();
                    model.ManureType.TotalN = nutrientsLoadingManure.NContent;
                    model.ManureType.P2O5 = nutrientsLoadingManure.PContent;
                    model.MgO = nutrientsLoadingManure.MgO;
                    model.NH4N = nutrientsLoadingManure.NH4N;
                    model.NO3N = nutrientsLoadingManure.NO3N;
                    model.SO3 = nutrientsLoadingManure.SO3;
                    model.K2O = nutrientsLoadingManure.K2O;
                    model.DryMatterPercent = nutrientsLoadingManure.DryMatterPercent;
                    model.UricAcid = nutrientsLoadingManure.UricAcid;
                    model.ManureType.MgO = nutrientsLoadingManure.MgO;
                    model.ManureType.NH4N = nutrientsLoadingManure.NH4N;
                    model.ManureType.NO3N = nutrientsLoadingManure.NO3N;
                    model.ManureType.SO3 = nutrientsLoadingManure.SO3;
                    model.ManureType.K2O = nutrientsLoadingManure.K2O;
                    model.ManureType.DryMatter = nutrientsLoadingManure.DryMatterPercent;
                    model.ManureType.Uric = nutrientsLoadingManure.UricAcid;
                    await BindDefaultNutrientForImportExportCheckAnswer(model, nutrientsLoadingManure);
                    var result = SetDefaultNutrientValue(model, manureType);
                    if (result != null)
                    {
                        return result;
                    }

                }

            }

            SetReportDataToSession(model);

            BindViewBegIsDataChangeForImportExport(i, model);
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in LivestockImportExportCheckAnswer() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            return RedirectForImportExportCheckAnswerError(model, ex);

        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> LivestockImportExportCheckAnswer(ReportViewModel model)
    {
        _logger.LogTrace($"Report Controller : LivestockImportExportCheckAnswer() post action called");
        Error? error = null;
        await ValidatePropertiesForLivestockImportExportCheckAnswer(model);

        BindNMPTFarmIdAndNameForNavigation(model);
        if (!ModelState.IsValid)
        {
            return View(model);
        }
        BindImportExportForCheckAnswer(model);
        decimal totalN = model.DefaultNutrientValue == Resource.lblIwantToEnterARecentOrganicMaterialAnalysis ? model.N.Value : model.ManureType.TotalN.Value;
        decimal totalP = model.DefaultNutrientValue == Resource.lblIwantToEnterARecentOrganicMaterialAnalysis ? model.P2O5.Value : model.ManureType.P2O5.Value;
        NutrientsLoadingManures nutrientsLoadingManure = new NutrientsLoadingManures();
        nutrientsLoadingManure.FarmID = model.FarmId.Value;
        nutrientsLoadingManure.Year = model.Year.Value;
        nutrientsLoadingManure.ManureLookupType = Enum.GetName(typeof(NMP.Commons.Enums.ImportExport), model.ImportExport);
        nutrientsLoadingManure.ManureTypeID = model.ManureTypeId.Value;
        nutrientsLoadingManure.ManureType = (string.IsNullOrWhiteSpace(model.OtherMaterialName) ? model.ManureTypeName : model.OtherMaterialName);
        nutrientsLoadingManure.Quantity = model.LivestockQuantity;
        nutrientsLoadingManure.NContent = totalN;
        nutrientsLoadingManure.PContent = totalP;
        nutrientsLoadingManure.NTotal = Math.Round(totalN * model.LivestockQuantity.Value, 0);
        nutrientsLoadingManure.PTotal = Math.Round(totalP * model.LivestockQuantity.Value, 0);
        nutrientsLoadingManure.ManureDate = model.LivestockImportExportDate;
        nutrientsLoadingManure.FarmName = model.ReceiverName;
        nutrientsLoadingManure.Address1 = model.Address1;
        nutrientsLoadingManure.Address2 = model.Address2;
        nutrientsLoadingManure.Address3 = model.Address3;
        nutrientsLoadingManure.Address4 = model.Address4;
        nutrientsLoadingManure.PostCode = model.Postcode;
        nutrientsLoadingManure.Comments = model.Comment;
        nutrientsLoadingManure.DryMatterPercent = model.DefaultNutrientValue == Resource.lblIwantToEnterARecentOrganicMaterialAnalysis ? model.DryMatterPercent : model.ManureType.DryMatter;
        nutrientsLoadingManure.UricAcid = model.DefaultNutrientValue == Resource.lblIwantToEnterARecentOrganicMaterialAnalysis ? model.UricAcid : model.ManureType.Uric;
        nutrientsLoadingManure.K2O = model.DefaultNutrientValue == Resource.lblIwantToEnterARecentOrganicMaterialAnalysis ? model.K2O : model.ManureType.K2O;
        nutrientsLoadingManure.MgO = model.DefaultNutrientValue == Resource.lblIwantToEnterARecentOrganicMaterialAnalysis ? model.MgO : model.ManureType.MgO;
        nutrientsLoadingManure.SO3 = model.DefaultNutrientValue == Resource.lblIwantToEnterARecentOrganicMaterialAnalysis ? model.SO3 : model.ManureType.SO3;
        nutrientsLoadingManure.NH4N = model.DefaultNutrientValue == Resource.lblIwantToEnterARecentOrganicMaterialAnalysis ? model.NH4N : model.ManureType.NH4N;
        nutrientsLoadingManure.NO3N = model.DefaultNutrientValue == Resource.lblIwantToEnterARecentOrganicMaterialAnalysis ? model.NO3N : model.ManureType.NO3N;
        model.EncryptedHarvestYear = _farmDataProtector.Protect(model.Year.ToString());
        if (!string.IsNullOrWhiteSpace(model.EncryptedId))
        {
            nutrientsLoadingManure.ID = Convert.ToInt32(_reportDataProtector.Unprotect(model.EncryptedId));
        }


        var jsonData = new
        {
            NutrientsLoadingManure = nutrientsLoadingManure,
            SaveDefaultForFarm = model.DefaultNutrientValue == Resource.lblIwantToEnterARecentOrganicMaterialAnalysis
        };
        string jsonString = JsonConvert.SerializeObject(jsonData);
        NutrientsLoadingManures nutrientsLoadingManureData = null;
        (error, nutrientsLoadingManureData) = await AddorUpdateLivestockImportExport(model, error, jsonString, nutrientsLoadingManureData);

        return await RedirectForImportExportCheckAnswerForAddOrUpdate(model, error, nutrientsLoadingManureData);
    }

    private async Task<IActionResult> RedirectForImportExportCheckAnswerForAddOrUpdate(ReportViewModel model, Error error, NutrientsLoadingManures nutrientsLoadingManureData)
    {
        if (nutrientsLoadingManureData != null && string.IsNullOrWhiteSpace(error?.Message))
        {
            string successMsg = _reportDataProtector.Protect(string.Format(Resource.MsgImportExportSuccessMsgContent1, string.IsNullOrWhiteSpace(model.EncryptedId) ? Resource.lblAdded : Resource.lblUpdated, model.ImportExport == (int)NMP.Commons.Enums.ImportExport.Import ? Resource.lblImport.ToLower() : Resource.lblExport.ToLower()));
            model = ResetReportDataFromSession(false,model.SessionId);
            SetReportDataToSession(model);
            return RedirectToAction(_manageImportExportAction, new
            {
                q = model.EncryptedFarmId,
                y = _farmDataProtector.Protect(model.Year.ToString()),
                r = successMsg,
                s = _reportDataProtector.Protect(Resource.lblTrue),
                sessionId = model.SessionId
            });
        }
        else
        {
            TempData["ErrorOnCheckYourAnswers"] = error.Message;
        }
        return RedirectToAction(_livestockImportExportCheckAnswerAction, new { sessionId = model.SessionId });
    }

    private async Task<(Error error, NutrientsLoadingManures nutrientsLoadingManureData)> AddorUpdateLivestockImportExport(ReportViewModel model, Error error, string jsonString, NutrientsLoadingManures nutrientsLoadingManureData)
    {
        if (!string.IsNullOrWhiteSpace(model.EncryptedId))
        {
            (nutrientsLoadingManureData, error) = await _reportLogic.UpdateNutrientsLoadingManuresAsync(jsonString);
        }
        else
        {
            (nutrientsLoadingManureData, error) = await _reportLogic.AddNutrientsLoadingManuresAsync(jsonString);
        }

        return (error, nutrientsLoadingManureData);
    }

    private static void BindImportExportForCheckAnswer(ReportViewModel model)
    {
        if (model.ImportExport == null && model.IsImport != null)
        {
            if (model.IsImport.Value)
            {
                model.ImportExport = (int)NMP.Commons.Enums.ImportExport.Import;
            }
            else
            {
                model.ImportExport = (int)NMP.Commons.Enums.ImportExport.Export;
            }
        }
    }

    private async Task ValidatePropertiesForLivestockImportExportCheckAnswer(ReportViewModel model)
    {
        if (model.IsDefaultNutrient == null && model.ManureTypeId != null)
        {
            (List<FarmManureTypeResponse> farmManureTypeList, _) = await _organicManureLogic.FetchFarmManureTypeByFarmId(model.FarmId.Value);
            if (farmManureTypeList.Count > 0)
            {
                farmManureTypeList = farmManureTypeList.Where(x => x.ManureTypeID == model.ManureTypeId).ToList();
                if (farmManureTypeList.Count > 0)
                {
                    ModelState.AddModelError("IsDefaultNutrient", string.Format(_stringFormat, string.Format(Resource.lblNutrientValuesForManureTypeNameYouAddedOnDate, model.ManureTypeName, model.DefaultFarmManureValueDate.Value.ToLocalTime().Date.ToString("dd MMMM yyyy", CultureInfo.GetCultureInfo("en-GB"))), Resource.lblNotSet));
                }
                else
                {
                    ModelState.AddModelError("IsDefaultNutrient", string.Format(_stringFormat, string.Format(Resource.lblNutrientValuesForManureTypeName, model.ManureTypeName), Resource.lblNotSet));
                }
            }
            else
            {
                ModelState.AddModelError("IsDefaultNutrient", string.Format(_stringFormat, string.Format(Resource.lblNutrientValuesForManureTypeName, model.ManureTypeName), Resource.lblNotSet));
            }
        }
    }

    [HttpGet]
    public async Task<IActionResult> ManageImportExport(string q, string y, string r, string s, string t,Guid? sessionId)
    {
        _logger.LogTrace($"Report Controller : ManageImportExport() action called");
        RemovePreviousSessionName();
        List<NutrientsLoadingManures> nutrientsLoadingManuresList = new List<NutrientsLoadingManures>();
        ReportViewModel model = new ReportViewModel();
        string action = string.Empty;
        if (!string.IsNullOrWhiteSpace(t))
        {
            action = _reportDataProtector.Unprotect(t);
        }
        model.SessionId = sessionId ?? model.SessionId;
        bool flowControl = true;
        IActionResult? redirectAction = null;
        if (!string.IsNullOrWhiteSpace(q))
        {
            model = ViewBegOrYearForManageImportExport(model, y);

            model.EncryptedId = null;

            model.IsComingFromSuccessMsg = false;
            int decryptedFarmId = Convert.ToInt32(_farmDataProtector.Unprotect(q));
            (FarmResponse farm, Error? error) = await _farmLogic.FetchFarmByIdAsync(decryptedFarmId);
            if (!string.IsNullOrWhiteSpace(error?.Message))
            {
                TempData[_error] = error.Message;
                return RedirectToAction(_farmSummaryAction, "Farm", new { q = q, sessionId = sessionId });

            }
            BindSuccessMsgForManageImportExport(y, r, s, model);
            model.FarmName = farm.Name;
            model.FarmId = decryptedFarmId;
            model.EncryptedFarmId = q;
            List<HarvestYear> harvestYearList = new List<HarvestYear>();
            (nutrientsLoadingManuresList, error) = await _reportLogic.FetchNutrientsLoadingManuresByFarmId(decryptedFarmId, model.Year ?? 0);
            if (!string.IsNullOrWhiteSpace(error?.Message))
            {
                TempData[_error] = error.Message;
                return RedirectToAction(_farmSummaryAction, "Farm", new { q = q, sessionId = sessionId });
            }
            BindNMPTFarmIdAndNameForNavigation(model);
            if (nutrientsLoadingManuresList?.Count > 0)
            {
                (flowControl, redirectAction) = await BindDataForManageImportExport(model, error, harvestYearList, nutrientsLoadingManuresList);
                if (!flowControl && redirectAction != null)
                {
                    return redirectAction;
                }
            }
            else
            {
                model.IsManageImportExport = false;
                SetReportDataToSession(model);
                return RedirectForManageImportExport(model, action);
            }
            SetReportDataToSession(model);
        }
        BindNMPTFarmIdAndNameForNavigation(model);
        SetReportDataToSession(model);
        (flowControl, redirectAction) = RedirectForImportExportIfNoRecord(nutrientsLoadingManuresList, model, action);
        if (!flowControl && redirectAction != null)
        {
            return redirectAction;
        }

        model.IsManageImportExport = true;
        SetReportDataToSession(model);
        return View(model);
    }

    private void RemovePreviousSessionName()
    {
        if (HttpContext.Session.Keys.Contains(_previousSessionName))
        {
            HttpContext.Session.Remove(_previousSessionName);
        }
    }

    private (bool flowControl, IActionResult? value) RedirectForImportExportIfNoRecord(List<NutrientsLoadingManures> nutrientsLoadingManuresList, ReportViewModel model, string action)
    {
        if (action == Resource.lblImport)
        {
            List<NutrientsLoadingManures> nutrientsLoadingManuresImportList = nutrientsLoadingManuresList.Where(c => c.ManureLookupType == Resource.lblImport).ToList();
            if (nutrientsLoadingManuresImportList.Count == 0)
            {
                return (flowControl: false, value: RedirectToAction(_isAnyLivestockImportAction, new { sessionId = model.SessionId }));
            }
        }
        else if (action == Resource.lblExport)
        {
            List<NutrientsLoadingManures> nutrientsLoadingManuresExportList = nutrientsLoadingManuresList.Where(c => c.ManureLookupType == Resource.lblExport).ToList();
            if (nutrientsLoadingManuresExportList.Count == 0)
            {
                return (flowControl: false, value: RedirectToAction(_isAnyLivestockExportAction, new { sessionId = model.SessionId }));
            }
        }

        return (flowControl: true, value: null);
    }

    private IActionResult RedirectForManageImportExport(ReportViewModel model, string action)
    {
        if (action == Resource.lblExport)
        {
            return RedirectToAction(_isAnyLivestockExportAction, new {sessionId=model.SessionId});
        }
        else
        {
            return RedirectToAction(_isAnyLivestockImportAction, new {sessionId=model.SessionId});
        }
    }

    private async Task<(bool flowControl, IActionResult value)> BindDataForManageImportExport(ReportViewModel model, Error? error, List<HarvestYear> harvestYearList, List<NutrientsLoadingManures> nutrientsLoadingManuresList)
    {
        if (nutrientsLoadingManuresList.Count == 0)
        {
            model.IsManageImportExport = false;
            SetReportDataToSession(model);
            return (flowControl: false, value: RedirectToAction(_isAnyLivestockImportAction, new { sessionId = model.SessionId }));
        }
        harvestYearList = BindHarvestYearListForImportExport(harvestYearList, nutrientsLoadingManuresList);

        harvestYearList = harvestYearList.OrderBy(x => x.Year).ToList();
        model.HarvestYear = harvestYearList;
        nutrientsLoadingManuresList.ForEach(x => x.EncryptedID = _reportDataProtector.Protect(x.ID.Value.ToString()));
        ViewBag.ImportList = nutrientsLoadingManuresList.Where(x => x.ManureLookupType?.ToUpper() == Resource.lblImport.ToUpper()).ToList();
        await BindViewBegForManageImportExport(model, error, nutrientsLoadingManuresList);
        return (flowControl: true, value: null);
    }

    private static List<HarvestYear> BindHarvestYearListForImportExport(List<HarvestYear> harvestYearList, List<NutrientsLoadingManures> nutrientsLoadingManuresList)
    {
        HarvestYear harvestYear = new HarvestYear();
        foreach (var nutrientsLoadingManure in nutrientsLoadingManuresList)
        {
            harvestYear.LastModifiedOn = nutrientsLoadingManure.ModifiedOn ?? nutrientsLoadingManure.CreatedOn.Value;
            harvestYear.Year = nutrientsLoadingManure.Year ?? 0;
            harvestYearList.Add(harvestYear);
        }
        return harvestYearList;
    }

    private ReportViewModel ViewBegOrYearForManageImportExport(ReportViewModel model, string y)
    {
        if (string.IsNullOrWhiteSpace(model.IsComingFromImportExportOverviewPage))
        {
            model = ResetReportDataFromSession(false,model.SessionId);
            SetReportDataToSession(model);
            ViewBag.IsManageImportExport = _reportDataProtector.Protect(Resource.lblTrue);
        }
        if (!string.IsNullOrWhiteSpace(y))
        {
            model.Year = Convert.ToInt32(_farmDataProtector.Unprotect(y));
            model.EncryptedHarvestYear = y;
        }
        return model;
    }

    private void BindSuccessMsgForManageImportExport(string y, string r, string s, ReportViewModel model)
    {
        if (!string.IsNullOrWhiteSpace(r))
        {
            TempData[_tempDataForSuccessMsg] = _reportDataProtector.Unprotect(r);
            if (!string.IsNullOrWhiteSpace(s))
            {
                ViewBag.isComingFromSuccessMsg = _reportDataProtector.Protect(Resource.lblTrue);
                TempData["succesMsgContent2"] = Resource.MsgImportExportSuccessMsgContent2;
                TempData["succesMsgContent3"] = string.Format(model.Country == (int)NMP.Commons.Enums.FarmCountry.Wales ? Resource.MsgImportExportSuccessMsgForWales : Resource.MsgImportExportSuccessMsgContent3, _farmDataProtector.Unprotect(y));
            }
        }
    }

    private async Task BindViewBegForManageImportExport(ReportViewModel model, Error? error, List<NutrientsLoadingManures> nutrientsLoadingManuresList)
    {
        await BindViewBegWithImportExportList(model, error, nutrientsLoadingManuresList);
        decimal? totalImports = (nutrientsLoadingManuresList.Where(x => x.ManureLookupType?.ToUpper() == Resource.lblImport.ToUpper()).Sum(x => x.NTotal));
        ViewBag.TotalImportsInKg = string.Format("{0:N2}", totalImports);
        decimal? totalExports = (nutrientsLoadingManuresList.Where(x => x.ManureLookupType?.ToUpper() == Resource.lblExport.ToUpper()).Sum(x => x.NTotal));
        ViewBag.TotalExportsInKg = string.Format("{0:N2}", totalExports);
        decimal netTotal = Math.Round((totalImports ?? 0) - (totalExports ?? 0), 0);
        ViewBag.NetTotal = string.Format("{0}{1}", netTotal > 0 ? "+" : "", string.Format("{0:N0}", netTotal));
        ViewBag.IsImport = _reportDataProtector.Protect(Resource.lblImport);
        ViewBag.IsExport = _reportDataProtector.Protect(Resource.lblExport);
    }

    private async Task BindViewBegWithImportExportList(ReportViewModel model, Error? error, List<NutrientsLoadingManures> nutrientsLoadingManuresList)
    {
        (FarmResponse farmData, error) = await _farmLogic.FetchFarmByIdAsync(model.FarmId.Value);
        if (string.IsNullOrWhiteSpace(error?.Message) && farmData != null)
        {
            (List<ManureType> ManureTypes, error) = await _mannerLogic.FetchManureTypeList((int)NMP.Commons.Enums.ManureGroup.LivestockManure, farmData.CountryID.Value);
            if (string.IsNullOrWhiteSpace(error?.Message) && ManureTypes?.Count > 0)
            {
                var allImportData = nutrientsLoadingManuresList
               .Where(x => x.ManureLookupType?.ToUpper() == Resource.lblImport.ToUpper())
               .Select(x => new
               {
                   Manure = x,
                   Unit = (ManureTypes.FirstOrDefault(mt => mt.Id.HasValue && mt.Id.Value == x.ManureTypeID)?.IsLiquid ?? false)
                    ? Resource.lblCubicMeters
                    : Resource.lbltonnes
               })
               .ToList();
                ViewBag.ImportList = allImportData;
                var allExportData = nutrientsLoadingManuresList
               .Where(x => x.ManureLookupType?.ToUpper() == Resource.lblExport.ToUpper())
               .Select(x => new
               {
                   Manure = x,
                   Unit = (ManureTypes.FirstOrDefault(mt => mt.Id.HasValue && mt.Id.Value == x.ManureTypeID)?.IsLiquid ?? false)
                    ? Resource.lblCubicMeters
                    : Resource.lbltonnes
               })
               .ToList();
                ViewBag.ExportList = allExportData;
            }
        }

    }

    [HttpGet]
    public async Task<IActionResult> IsAnyLivestockNumber(Guid? sessionId)
    {
        _logger.LogTrace("Report Controller : IsAnyLivestockNumber() action called");
        ReportViewModel? model = GetReportDataFromSession(sessionId);
        try
        {
            if (model == null)
            {
                return RedirectToAction(_farmListAction, "Farm", new {sessionId});
            }
            BindNMPTFarmIdAndNameForNavigation(model);
            (List<NutrientsLoadingLiveStockViewModel> nutrientsLoadingLiveStockList, _) = await _reportLogic.FetchLivestockByFarmIdAndYear(model.FarmId.Value, model.Year ?? 0, IsScotland(model));
            ViewBag.LiveStockList = nutrientsLoadingLiveStockList;
            (NutrientsLoadingFarmDetail? nutrientsLoadingFarmDetails, _) = await _reportLogic.FetchNutrientsLoadingFarmDetailsByFarmIdAndYearAsync(model.FarmId ?? 0, model.Year ?? 0);
            if (nutrientsLoadingFarmDetails != null)
            {
                model.IsAnyLivestockNumber = nutrientsLoadingFarmDetails.IsAnyLivestockNumber;
            }

        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in IsAnyLivestockNumber() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);

            TempData[_tempDataErrorOnLivestockManureNitrogenReport] = ex.Message;
            return RedirectToAction(_livestockManureNitrogenReportChecklist, new {sessionId});

        }
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> IsAnyLivestockNumber(ReportViewModel model)
    {
        _logger.LogTrace("Report Controller : IsAnyLivestockNumber() post action called");
        try
        {
            if (model.IsAnyLivestockNumber == null)
            {
                ModelState.AddModelError(_isAnyLivestockNumber, Resource.MsgSelectAnOptionBeforeContinuing);
            }
            BindNMPTFarmIdAndNameForNavigation(model);
            if (!ModelState.IsValid)
            {
                return View(model);
            }
            ReportViewModel? reportModel = GetReportDataFromSession(model.SessionId);

            if (model.IsLivestockCheckAnswer && model.IsAnyLivestockNumber == reportModel?.IsAnyLivestockNumber)
            {
                SetReportDataToSession(model);
                return RedirectToAction(_livestockCheckAnswerAction, new {sessionId = model.SessionId});
            }

            SetReportDataToSession(model);

            if (model.IsAnyLivestockNumber == false)
            {
                (List<NutrientsLoadingLiveStockViewModel> nutrientsLoadingLiveStockList, Error? error) = await _reportLogic.FetchLivestockByFarmIdAndYear(model.FarmId.Value, model.Year ?? 0, IsScotland(model));

                (var NutrientsLoadingFarmDetailsData, error) = await BindNutrientsLoadingFarmDetailData(model);
                if (NutrientsLoadingFarmDetailsData != null && string.IsNullOrWhiteSpace(error?.Message))
                {
                    (_, error) = await _reportLogic.AddNutrientsLoadingFarmDetailsAsync(NutrientsLoadingFarmDetailsData);
                }

                SetReportDataToSession(model);
                if (!string.IsNullOrWhiteSpace(error?.Message))
                {
                    TempData[_tempDataErrorOnLivestockManureNitrogenReport] = error.Message;
                    return RedirectToAction(_livestockManureNitrogenReportChecklist, new {sessionId = model.SessionId});
                }
                if (nutrientsLoadingLiveStockList.Count > 0)
                {
                    return RedirectToAction(_manageLivestockAction, new { q = model.EncryptedFarmId, y = model.EncryptedHarvestYear, sessionId = model.SessionId });
                }
                else
                {
                    return RedirectToAction(_livestockManureNitrogenReportChecklist, new {sessionId = model.SessionId});
                }
            }

            return RedirectToAction("LivestockGroup", new {sessionId = model.SessionId});
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in IsAnyLivestockNumber() post action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["ErrorOnIsAnyLivestockNumber"] = ex.Message;
            return View(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> LivestockGroup(Guid? sessionId)
    {
        _logger.LogTrace("Report Controller : LivestockGroup() action called");
        ReportViewModel? model = GetReportDataFromSession(sessionId);

        if (model == null)
        {
            return RedirectToAction(_farmListAction, "Farm", new {sessionId});
        }
        BindNMPTFarmIdAndNameForNavigation(model);
        try
        {
            (List<NutrientsLoadingLiveStockViewModel> nutrientsLoadingLiveStockList, Error error) = await _reportLogic.FetchLivestockByFarmIdAndYear(model.FarmId.Value, model.Year ?? 0, IsScotland(model));
            ViewBag.LiveStockList = nutrientsLoadingLiveStockList;
            (List<CommonResponse> livestockGroups, error) = await _reportLogic.FetchLivestockGroupList();
            if (error == null || string.IsNullOrWhiteSpace(error.Message))
            {
                ViewBag.LivestockGroups = livestockGroups;
            }
            else
            {
                TempData["ErrorOnIsAnyLivestock"] = error.Message;
                return RedirectToAction(_isAnyLivestockNumber, new {sessionId} );
            }
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in LivestockGroup() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);

            TempData["ErrorOnIsAnyLivestockNumber"] = ex.Message;
            return RedirectToAction(_isAnyLivestockNumber, new {sessionId} );

        }
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> LivestockGroup(ReportViewModel model)
    {
        _logger.LogTrace("Report Controller : LivestockGroup() post action called");
        Error? error = new Error();
        try
        {
            if (model.LivestockGroupId == null)
            {
                ModelState.AddModelError("LivestockGroupId", Resource.MsgSelectAnOptionBeforeContinuing);
            }
            BindNMPTFarmIdAndNameForNavigation(model);
            if (!ModelState.IsValid)
            {
                (List<NutrientsLoadingLiveStockViewModel> nutrientsLoadingLiveStockList, error) = await _reportLogic.FetchLivestockByFarmIdAndYear(model.FarmId.Value, model.Year ?? 0, IsScotland(model));
                ViewBag.LiveStockList = nutrientsLoadingLiveStockList;
                (List<CommonResponse> livestockGroups, error) = await _reportLogic.FetchLivestockGroupList();
                if (livestockGroups?.Any() == true)
                {
                    ViewBag.LivestockGroups = livestockGroups;
                }
                return View(model);
            }
            (CommonResponse livestockGroup, error) = await _reportLogic.FetchLivestockGroupById(model.LivestockGroupId ?? 0);
            if (error == null || string.IsNullOrWhiteSpace(error.Message))
            {
                model.LivestockGroupName = livestockGroup.Name;
            }
            else
            {
                TempData[_tempDataErrorOnLivestockGroup] = error.Message;
                return View(model);
            }

            ReportViewModel reportModel = GetReportDataFromSession(model.SessionId) ?? new ReportViewModel();

            if (model.IsLivestockCheckAnswer)
            {
                if (model.LivestockGroupId == reportModel.LivestockGroupId && !model.IsLivestockGroupChange)
                {
                    SetReportDataToSession(model);
                    return RedirectToAction(_livestockCheckAnswerAction, new {sessionId = model.SessionId});
                }
                else
                {
                    model.IsLivestockGroupChange = true;
                }
            }

            SetReportDataToSession(model);

            return RedirectToAction("LivestockType", new {sessionId = model.SessionId});
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in LivestockGroup() post action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData[_tempDataErrorOnLivestockGroup] = ex.Message;
            return View(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> LivestockType(Guid? sessionId)
    {
        _logger.LogTrace("Report Controller : LivestockType() action called");
        ReportViewModel? model = GetReportDataFromSession(sessionId);
        if (model == null)
        {
            return RedirectToAction(_farmListAction, "Farm", new {sessionId});
        }
        try
        {
            BindNMPTFarmIdAndNameForNavigation(model);
            (List<LivestockTypeResponse> livestockTypes, Error error) = await _reportLogic.FetchLivestockTypesByGroupId(model.LivestockGroupId ?? 0);
            if (error == null || string.IsNullOrWhiteSpace(error.Message))
            {
                ViewBag.LivestockTypes = livestockTypes;
            }
            else
            {
                TempData[_tempDataErrorOnLivestockGroup] = error.Message;
                return RedirectToAction("LivestockGroup", new {sessionId}   );
            }
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in LivestockType() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);

            TempData[_tempDataErrorOnLivestockGroup] = ex.Message;
            return RedirectToAction("LivestockGroup", new {sessionId = sessionId});

        }
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> LivestockType(ReportViewModel model)
    {
        _logger.LogTrace("Report Controller : LivestockType() post action called");
        try
        {
            if (model.LivestockTypeId == null)
            {
                ModelState.AddModelError("LivestockTypeId", Resource.MsgSelectAnOptionBeforeContinuing);
            }
            (List<LivestockTypeResponse> livestockTypes, Error error) = await _reportLogic.FetchLivestockTypesByGroupId(model.LivestockGroupId ?? 0);
            model.LivestockTypeName = GetLivestockTypeName(livestockTypes.FirstOrDefault(x => x.ID == model.LivestockTypeId), IsScotland(model));

            BindNMPTFarmIdAndNameForNavigation(model);
            if (!ModelState.IsValid)
            {
                if (error == null || string.IsNullOrWhiteSpace(error.Message))
                {
                    ViewBag.LivestockTypes = livestockTypes;
                }
                return View(model);
            }

            if (model.IsLivestockCheckAnswer && !model.IsLivestockGroupChange)
            {
                SetReportDataToSession(model);
                return RedirectToAction(_livestockCheckAnswerAction, new {sessionId = model.SessionId});
            }
            ReportViewModel? reportModel = GetReportDataFromSession(model.SessionId);
            if (reportModel != null && reportModel.LivestockTypeId != model.LivestockTypeId)
            {
                model.IsLivestockTypeChange = true;
            }
            SetReportDataToSession(model);
            var cattle = (int)NMP.Commons.Enums.LivestockGroup.Cattle;
            var sheep = (int)NMP.Commons.Enums.LivestockGroup.Sheep;
            var goatsDeerOrHorses = (int)NMP.Commons.Enums.LivestockGroup.GoatsDeerOrHorses;

            if (model.LivestockGroupId == cattle || model.LivestockGroupId == sheep || model.LivestockGroupId == goatsDeerOrHorses)
            {
                model.AverageOccupancy = null;
                SetReportDataToSession(model);
                return RedirectToAction(_livestockNumberQuestion, new {sessionId = model.SessionId});
            }
            else
            {
                SetReportDataToSession(model);
                return RedirectToAction("NonGrazingLivestockAverageNumber", new {sessionId = model.SessionId});
            }
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in LivestockType() post action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["ErrorOnLivestockType"] = ex.Message;
            return View(model);
        }
    }
    [HttpGet]
    public async Task<IActionResult> LivestockNumberQuestion(Guid? sessionId)
    {
        _logger.LogTrace("Report Controller : LivestockNumberQuestion() action called");
        ReportViewModel? model = GetReportDataFromSession(sessionId);

        if (model == null)
        {
            return RedirectToAction(_farmListAction, "Farm", new {sessionId});
        }

        try
        {
            BindNMPTFarmIdAndNameForNavigation(model);
            if (model.LivestockGroupId == (int)Enums.LivestockGroup.GoatsDeerOrHorses)
            {
                ViewBag.LivestockCategory = Resource.lblLivestock;
            }
            else
            {
                ViewBag.LivestockCategory = model.LivestockGroupName?.ToLower();
            }
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in LivestockNumberQuestion() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);

            TempData["ErrorOnLivestockType"] = ex.Message;
            return RedirectToAction("LivestockType", new {sessionId = sessionId});

        }
        return View(model);
    }
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> LivestockNumberQuestion(ReportViewModel model)
    {
        _logger.LogTrace("Report Controller : LivestockNumberQuestion() post action called");
        try
        {
            if (model.LivestockNumberQuestion == null)
            {
                ModelState.AddModelError(_livestockNumberQuestion, Resource.MsgSelectAnOptionBeforeContinuing);
            }
            BindViewBegForLivestockCategoryForLivestockNumberQuestion(model);
            BindNMPTFarmIdAndNameForNavigation(model);
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            ReportViewModel? reportModel = GetReportDataFromSession(model.SessionId);


            if (model.IsLivestockCheckAnswer && model.LivestockNumberQuestion == reportModel?.LivestockNumberQuestion && !model.IsLivestockGroupChange)
            {
                SetReportDataToSession(model);
                return RedirectToAction(_livestockCheckAnswerAction, new {sessionId = model.SessionId});
            }

            SetReportDataToSession(model);
            if (model.LivestockNumberQuestion == (int)NMP.Commons.Enums.LivestockNumberQuestion.ANumberForEachMonth)
            {
                return RedirectToAction("LivestockNumbersMonthly", new {sessionId = model.SessionId});
            }
            else
            {
                return RedirectToAction(_averageNumber, new {sessionId = model.SessionId});
            }

        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in LivestockNumberQuestion() post action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["ErrorOnLivestockNumberQuestion"] = ex.Message;
            return View(model);
        }
    }

    private void BindViewBegForLivestockCategoryForLivestockNumberQuestion(ReportViewModel model)
    {
        if (model.LivestockGroupId == (int)Enums.LivestockGroup.GoatsDeerOrHorses)
        {
            ViewBag.LivestockCategory = Resource.lblLivestock;
        }
        else
        {
            ViewBag.LivestockCategory = model.LivestockGroupName?.ToLower();
        }
    }

    private static bool IsScotland(ReportViewModel model)
    {
        return model.FarmRB209CountryID == (int)NMP.Commons.Enums.RB209Country.Scotland;
    }

    private static string? GetLivestockTypeName(LivestockTypeResponse? livestockType, bool isScotland)
    {
        return isScotland ? livestockType?.ScotlandName : livestockType?.Name;
    }

    private void BindLivestockCategory(ReportViewModel model)
    {
        if (model.LivestockGroupId != (int)Enums.LivestockGroup.GoatsDeerOrHorses)
        {
            ViewBag.LivestockCategory = model.LivestockGroupName;
        }
        else
        {

            string groupName = model.LivestockTypeName.Split(' ', StringSplitOptions.RemoveEmptyEntries)[0].Trim(',').ToLower();
            if (!string.IsNullOrWhiteSpace(groupName) && (groupName.Equals(Resource.lblGoat) || groupName.Equals(Resource.lblHorse)))
            {
                groupName = groupName + "s";
            }
            ViewBag.LivestockCategory = groupName;
        }
    }

    private async Task BindNitrogenAndPhosphate(ReportViewModel model)
    {
        (List<LivestockTypeResponse> livestockTypes, _) = await _reportLogic.FetchLivestockTypesByGroupId(model.LivestockGroupId ?? 0);
        model.NitrogenStandard = livestockTypes.FirstOrDefault(x => x.ID == model.LivestockTypeId)?.NByUnit;
        model.PhosphateStandard = livestockTypes.FirstOrDefault(x => x.ID == model.LivestockTypeId)?.P2O5;
    }
    [HttpGet]
    public async Task<IActionResult> LivestockNumbersMonthly(Guid? sessionId)
    {
        _logger.LogTrace("Report Controller : LivestockNumbersMonthly() action called");
        ReportViewModel? model = GetReportDataFromSession(sessionId);

        if (model == null)
        {
            return RedirectToAction(_farmListAction, "Farm", new {sessionId});
        }
        try
        {
            BindNMPTFarmIdAndNameForNavigation(model);
            await BindNitrogenAndPhosphate(model);
            SetReportDataToSession(model);

            BindLivestockCategory(model);
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in LivestockNumbersMonthly() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);

            TempData["ErrorOnLivestockNumberQuestion"] = ex.Message;
            return RedirectToAction(_livestockNumberQuestion, new {sessionId = model.SessionId});

        }
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> LivestockNumbersMonthly(ReportViewModel model)
    {
        _logger.LogTrace("Report Controller : LivestockNumbersMonthly() post action called");
        try
        {
            // Overflowing/non-numeric input is already reported with the range message by this call
            bool hasMonthBindingError = ReplaceLivestockMonthBindingErrors();
            if (!hasMonthBindingError &&
               model.NumbersInJanuary == null &&
               model.NumbersInFebruary == null &&
               model.NumbersInMarch == null &&
               model.NumbersInApril == null &&
               model.NumbersInMay == null &&
               model.NumbersInJune == null &&
               model.NumbersInJuly == null &&
               model.NumbersInAugust == null &&
               model.NumbersInSeptember == null &&
               model.NumbersInOctober == null &&
               model.NumbersInNovember == null &&
               model.NumbersInDecember == null)
            {
                ModelState.AddModelError(_numberInJanuary, Resource.MsgEnterAtLeastOneValue);
            }
            else
            {
                var monthMappings = new Dictionary<string, int?>
                {
                    { _numberInJanuary, model.NumbersInJanuary },
                    { "NumbersInFebruary", model.NumbersInFebruary },
                    { "NumbersInMarch", model.NumbersInMarch },
                    { "NumbersInApril", model.NumbersInApril },
                    { "NumbersInMay", model.NumbersInMay },
                    { "NumbersInJune", model.NumbersInJune },
                    { "NumbersInJuly",model.NumbersInJuly},
                    { "NumbersInAugust", model.NumbersInAugust },
                    { "NumbersInSeptember", model.NumbersInSeptember },
                    { "NumbersInOctober",model.NumbersInOctober},
                    { "NumbersInNovember", model.NumbersInNovember },
                    { "NumbersInDecember", model.NumbersInDecember }
                };
                foreach (var field in monthMappings)
                {
                    if (field.Value < 0 || field.Value > 999999)
                    {
                        ValidateLiveStockMonth(field.Key);
                    }
                }
            }

            BindNMPTFarmIdAndNameForNavigation(model);

            if (!ModelState.IsValid)
            {
                BindModelStateErrorForLivestockNumberMonthly();
                BindLivestockCategory(model);
                return View(model);
            }

            if (model.IsLivestockCheckAnswer && !model.IsLivestockGroupChange)
            {
                SetReportDataToSession(model);
                return RedirectToAction(_livestockCheckAnswerAction, new {sessionId = model.SessionId});
            }

            model.AverageNumber = null;
            SetReportDataToSession(model);

            return await Task.FromResult(RedirectToAction(_livestockCheckAnswerAction, new {sessionId = model.SessionId}));
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in LivestockNumbersMonthly() post action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["ErrorOnLivestockNumbersMonthly"] = ex.Message;
            return View(model);
        }
    }

    private void BindModelStateErrorForLivestockNumberMonthly()
    {
        var monthMappings = new Dictionary<string, string>
                {
                    { _numberInJanuary, string.Format(Resource.lblTheMonthsOf,Resource.lblJanuary) },
                    { "NumbersInFebruary", string.Format(Resource.lblTheMonthsOf,Resource.lblFebruary) },
                    { "NumbersInMarch", string.Format(Resource.lblTheMonthsOf,Resource.lblMarch) },
                    { "NumbersInApril", string.Format(Resource.lblTheMonthsOf,Resource.lblApril) },
                    { "NumbersInMay", string.Format(Resource.lblTheMonthsOf,Resource.lblMay) },
                    { "NumbersInJune", string.Format(Resource.lblTheMonthsOf,Resource.lblJune) },
                    { "NumbersInJuly", string.Format(Resource.lblTheMonthsOf,Resource.lblJuly) },
                    { "NumbersInAugust", string.Format(Resource.lblTheMonthsOf,Resource.lblAugust) },
                    { "NumbersInSeptember", string.Format(Resource.lblTheMonthsOf,Resource.lblSeptember) },
                    { "NumbersInOctober", string.Format(Resource.lblTheMonthsOf,Resource.lblOctober) },
                    { "NumbersInNovember", string.Format(Resource.lblTheMonthsOf,Resource.lblNovember) },
                    { "NumbersInDecember", string.Format(Resource.lblTheMonthsOf,Resource.lblDecember) }
                };
        foreach (var mapping in monthMappings)
        {
            if (ModelState.TryGetValue(mapping.Key, out var entry) &&
                entry.Errors.Count > 0 &&
                entry.Errors[0].ErrorMessage.Contains(mapping.Key))
            {
                entry.Errors[0] = new ModelError(
                    entry.Errors[0].ErrorMessage.Replace(mapping.Key, mapping.Value));
            }
        }
    }

    // Model binding fails (value becomes null with a generic message) when the input does not fit in an int.
    // Replace that generic error with the range validation message.
    private bool ReplaceLivestockMonthBindingErrors()
    {
        string[] monthKeys =
        [
            _numberInJanuary, "NumbersInFebruary", "NumbersInMarch", "NumbersInApril",
            "NumbersInMay", "NumbersInJune", "NumbersInJuly", "NumbersInAugust",
            "NumbersInSeptember", "NumbersInOctober", "NumbersInNovember", "NumbersInDecember"
        ];

        bool replaced = false;
        foreach (string key in monthKeys)
        {
            if (ModelState.TryGetValue(key, out var entry) && entry.Errors.Count > 0)
            {
                entry.Errors.Clear();
                ValidateLiveStockMonth(key);
                replaced = true;
            }
        }
        return replaced;
    }

    private void ValidateLiveStockMonth(string key)
    {
        ModelState.AddModelError(key, string.Format(Resource.MsgEnterAValueBetweenValue, 0, 999999));
    }

    [HttpGet]
    public async Task<IActionResult> AverageNumber(Guid? sessionId)
    {
        _logger.LogTrace("Report Controller : AverageNumber() action called");
        ReportViewModel? model = GetReportDataFromSession(sessionId);
        try
        {
            if (model == null)
            {
                return RedirectToAction(_farmListAction, "Farm", new {sessionId});
            }
            BindNMPTFarmIdAndNameForNavigation(model);
            await BindNitrogenAndPhosphate(model);
            SetReportDataToSession(model);
            BindLivestockCategory(model);
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in AverageNumber() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);

            TempData["ErrorOnAverageNumber"] = ex.Message;
            return RedirectToAction(_livestockNumberQuestion, new {sessionId});

        }
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AverageNumber(ReportViewModel model)
    {
        _logger.LogTrace("Report Controller : AverageNumber() post action called");
        try
        {
            ValidateAverageNumberProperty(model);
            BindNMPTFarmIdAndNameForNavigation(model);

            if (!ModelState.IsValid)
            {
                BindLivestockCategory(model);
                return View(model);
            }
            model.NumbersInJanuary = null;
            model.NumbersInFebruary = null;
            model.NumbersInMarch = null;
            model.NumbersInApril = null;
            model.NumbersInMay = null;
            model.NumbersInJune = null;
            model.NumbersInJuly = null;
            model.NumbersInAugust = null;
            model.NumbersInSeptember = null;
            model.NumbersInOctober = null;
            model.NumbersInNovember = null;
            model.NumbersInDecember = null;

            if (model.IsLivestockCheckAnswer && !model.IsLivestockGroupChange)
            {
                SetReportDataToSession(model);
                return RedirectToAction(_livestockCheckAnswerAction, new {sessionId = model.SessionId});
            }

            SetReportDataToSession(model);

            return await Task.FromResult(RedirectToAction(_livestockCheckAnswerAction, new {sessionId = model.SessionId}));
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in AverageNumber() post action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["ErrorOnAverageNumber"] = ex.Message;
            return View(model);
        }
    }

    private void ValidateAverageNumberProperty(ReportViewModel model)
    {
        if (model.AverageNumber == null)
        {
            ModelState.AddModelError(_averageNumber, string.Format(Resource.MsgEnterTheAverageNumberOfThisTypeFor, model.Year));
        }
        else
        {
            if (model.AverageNumber < 0 || model.AverageNumber > 999999)
            {
                ModelState.AddModelError(_averageNumber, string.Format(Resource.MsgEnterAValueBetweenValue, 0, 999999));
            }
            if (model.AverageNumber % 1 != 0)
            {
                ModelState.AddModelError(_averageNumber, string.Format(Resource.MsgEnterAnAmountBetweenXAndYWithNoDecimalPlaces, 0, 999999));
            }
        }
        if (!ModelState.IsValid)
        {
            UpdateNumericValidationError(_averageNumber, Resource.lblValue.ToLower(), Resource.lblAverageNumberForError, 0, 999999);
        }
    }

    [HttpGet]
    public async Task<IActionResult> NonGrazingLivestockAverageNumber(Guid? sessionId)
    {
        _logger.LogTrace("Report Controller : NonGrazingLivestockAverageNumber() action called");
        ReportViewModel? model = GetReportDataFromSession(sessionId);

        if (model == null)
        {
            return RedirectToAction(_farmListAction, "Farm", new {sessionId});
        }

        BindNMPTFarmIdAndNameForNavigation(model);
        try
        {
            await FillLivestockTypesByGroupId(model);
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in NonGrazingLivestockAverageNumber() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);

            TempData["ErrorOnLivestockType"] = ex.Message;
            return RedirectToAction("LivestockType", new {sessionId = model.SessionId});

        }
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> NonGrazingLivestockAverageNumber(ReportViewModel model)
    {
        _logger.LogTrace("Report Controller : NonGrazingLivestockAverageNumber() post action called");
        try
        {
            if (model.AverageNumberOfPlaces == null)
            {
                ModelState.AddModelError("AverageNumberOfPlaces", string.Format(Resource.MsgEnterTheAverageTotalNumberOfThis, model.LivestockGroupName, model.Year));
            }
            if (!ModelState.IsValid)
            {
                UpdateNumericValidationError("AverageNumberOfPlaces", Resource.lblValue.ToLower(), Resource.lblAverageNumberOfPlacesForError, 0, 999999);
            }
            BindNMPTFarmIdAndNameForNavigation(model);
            if (!ModelState.IsValid)
            {
                await FillLivestockTypesByGroupId(model);
                return View(model);
            }
            model.NumbersInJanuary = null;
            model.NumbersInFebruary = null;
            model.NumbersInMarch = null;
            model.NumbersInApril = null;
            model.NumbersInMay = null;
            model.NumbersInJune = null;
            model.NumbersInJuly = null;
            model.NumbersInAugust = null;
            model.NumbersInSeptember = null;
            model.NumbersInOctober = null;
            model.NumbersInNovember = null;
            model.NumbersInDecember = null;

            model.LivestockNumberQuestion = null;
            model.AverageNumber = null;

            if (model.IsLivestockCheckAnswer && !model.IsLivestockGroupChange)
            {
                SetReportDataToSession(model);
                return RedirectToAction(_livestockCheckAnswerAction, new {sessionId = model.SessionId});
            }

            SetReportDataToSession(model);

            return RedirectToAction(_occupancyAndStandard, new {sessionId = model.SessionId});
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in NonGrazingLivestockAverageNumber() post action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["ErrorOnNonGrazingLivestockAverageNumber"] = ex.Message;
            return View(model);
        }
    }

    private async Task FillLivestockTypesByGroupId(ReportViewModel model)
    {
        if (model.IsLivestockTypeChange)
        {
            (List<LivestockTypeResponse> livestockTypes, _) = await _reportLogic.FetchLivestockTypesByGroupId(model.LivestockGroupId ?? 0);
            model.NitrogenStandard = livestockTypes.FirstOrDefault(x => x.ID == model.LivestockTypeId)?.NByUnit;
            model.AverageOccupancy = (int?)livestockTypes.FirstOrDefault(x => x.ID == model.LivestockTypeId)?.Occupancy;
            model.PhosphateStandard = livestockTypes.FirstOrDefault(x => x.ID == model.LivestockTypeId)?.P2O5;
        }
    }

    [HttpGet]
    public async Task<IActionResult> OccupancyAndStandard(Guid? sessionId)  //pig, poultry
    {
        _logger.LogTrace("Report Controller : OccupancyAndStandard() action called");
        ReportViewModel? model = GetReportDataFromSession(sessionId);

        if (model == null)
        {
            return RedirectToAction(_farmListAction, "Farm", new {sessionId});
        }

        BindNMPTFarmIdAndNameForNavigation(model);
        try
        {
            (List<LivestockTypeResponse> livestockTypes, _) = await _reportLogic.FetchLivestockTypesByGroupId(model.LivestockGroupId ?? 0);
            var livestock = livestockTypes.FirstOrDefault(x => x.ID == model.LivestockTypeId);

            ViewBag.NitrogenStandard = livestock?.NByUnit;
            ViewBag.AverageOccupancy = livestock?.Occupancy ?? 0;
            ViewBag.PhosphateStandard = livestock?.P2O5;

        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in OccupancyAndStandard() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["ErrorOnNonGrazingLivestockAverageNumber"] = ex.Message;
            return RedirectToAction("NonGrazingLivestockAverageNumber", new {sessionId = model.SessionId});
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> OccupancyAndStandard(ReportViewModel model)
    {
        _logger.LogTrace("Report Controller : OccupancyAndStandard() post action called");
        try
        {
            if (model.OccupancyAndNitrogenOptions == null)
            {
                ModelState.AddModelError("OccupancyAndNitrogenOptions", Resource.MsgSelectAnOptionBeforeContinuing);
            }

            (List<LivestockTypeResponse> livestockTypes, _) = await _reportLogic.FetchLivestockTypesByGroupId(model.LivestockGroupId ?? 0);
            decimal? defaultNitrogenStandard = null;
            int? defaultAverageOccupancy = null;
            decimal? defaultPhosphateStandard = null;
            var livestock = livestockTypes.FirstOrDefault(x => x.ID == model.LivestockTypeId);
            defaultNitrogenStandard = livestock?.NByUnit;
            defaultAverageOccupancy = Convert.ToInt32(livestock?.Occupancy ?? 0);
            defaultPhosphateStandard = livestock?.P2O5;

            ViewBag.NitrogenStandard = defaultNitrogenStandard;
            ViewBag.AverageOccupancy = defaultAverageOccupancy;
            ViewBag.PhosphateStandard = defaultPhosphateStandard;

            BindNMPTFarmIdAndNameForNavigation(model);

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            SetReportDataToSession(model);
            if (model.IsLivestockCheckAnswer && !model.IsLivestockGroupChange && model.OccupancyAndNitrogenOptions == (int)NMP.Commons.Enums.OccupancyNitrogenOptions.UseDefault)
            {
                model.NitrogenStandard = defaultNitrogenStandard;
                model.AverageOccupancy = defaultAverageOccupancy;
                SetReportDataToSession(model);
                return RedirectToAction(_livestockCheckAnswerAction, new {sessionId = model.SessionId});
            }
            if (model.OccupancyAndNitrogenOptions == (int)NMP.Commons.Enums.OccupancyNitrogenOptions.ChangeOccupancy)
            {
                return RedirectToAction(_occupancy, new {sessionId = model.SessionId});
            }
            else if (model.OccupancyAndNitrogenOptions == (int)NMP.Commons.Enums.OccupancyNitrogenOptions.ChangeNitrogen)
            {
                return RedirectToAction(_nitrogenStandard, new {sessionId = model.SessionId});
            }
            else
            {
                model.AverageOccupancy = defaultAverageOccupancy;
                model.NitrogenStandard = defaultNitrogenStandard;
                SetReportDataToSession(model);

                return RedirectToAction(_livestockCheckAnswerAction, new {sessionId = model.SessionId});
            }
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in OccupancyAndStandard() post action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["ErrorOnOccupancyAndStandard"] = ex.Message;
            return View(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Occupancy(Guid? sessionId)  //pig, poultry
    {
        _logger.LogTrace("Report Controller : Occupancy() action called");
        ReportViewModel? model = GetReportDataFromSession(sessionId);

        if (model == null)
        {
            return RedirectToAction(_farmListAction, "Farm", new {sessionId});
        }

        BindNMPTFarmIdAndNameForNavigation(model);
        try
        {
            (List<LivestockTypeResponse> livestockTypes, _) = await _reportLogic.FetchLivestockTypesByGroupId(model.LivestockGroupId ?? 0);
            var livestock = livestockTypes.FirstOrDefault(x => x.ID == model.LivestockTypeId);
            if (model.NitrogenStandard == null)
            {
                model.NitrogenStandard = livestock?.NByUnit;
            }

            if (model.AverageOccupancy == null)
            {
                model.AverageOccupancy = Convert.ToInt32(livestock?.Occupancy ?? 0);
            }

            if (model.PhosphateStandard == null)
            {
                model.PhosphateStandard = livestock?.P2O5;
            }

        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in Occupancy() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);

            TempData["ErrorOnOccupancyAndStandard"] = ex.Message;
            return RedirectToAction(_occupancyAndStandard, new {sessionId = model.SessionId});

        }
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Occupancy(ReportViewModel model)
    {
        _logger.LogTrace("Report Controller : Occupancy() post action called");
        try
        {
            List<LivestockTypeResponse> livestockTypes = new List<LivestockTypeResponse>();
            Error? error = new Error();
            if (model.AverageOccupancy == null)
            {
                ModelState.AddModelError(_averageOccupancy, Resource.MsgEnterTheAverageOccupancy);
            }
            else if (model.AverageOccupancy < 0 || model.AverageOccupancy > 100)
            {
                ModelState.AddModelError(_averageOccupancy, string.Format(Resource.MsgEnterValueInBetween, Resource.lblOccupancy, 0, 100));
            }
            if (!ModelState.IsValid)
            {
                UpdateNumericValidationError(_averageOccupancy, Resource.lblValue.ToLower(), Resource.lblWhatIsTheAverageOccupancy, 0, 100);
            }

            BindNMPTFarmIdAndNameForNavigation(model);
            if (!ModelState.IsValid)
            {
                (livestockTypes, error) = await _reportLogic.FetchLivestockTypesByGroupId(model.LivestockGroupId ?? 0);
                var livestock = livestockTypes.FirstOrDefault(x => x.ID == model.LivestockTypeId);
                model.NitrogenStandard = livestock?.NByUnit;
                model.AverageOccupancy = Convert.ToInt32(livestock?.Occupancy ?? 0);
                model.PhosphateStandard = livestock?.P2O5;
                return View(model);
            }

            //calculation for N standard and P2O5 standard on default occupancy change
            (livestockTypes, error) = await _reportLogic.FetchLivestockTypesByGroupId(model.LivestockGroupId ?? 0);
            var livestockType = livestockTypes.FirstOrDefault(x => x.ID == model.LivestockTypeId);
            var defaultOccupancy = livestockType?.Occupancy ?? 0;
            var defaultNitrogenStandard = livestockType?.NByUnit;
            var defaultPhosphate = livestockType?.P2O5;
            if (model.AverageOccupancy != defaultOccupancy)
            {
                var nitrogenStandardFor100PercentOccupancy = (defaultNitrogenStandard / defaultOccupancy) * 100;
                var phosphateStandardFor100PercentOccupancy = (defaultPhosphate / defaultOccupancy) * 100;
                decimal nitrogen = (nitrogenStandardFor100PercentOccupancy * model.AverageOccupancy) ?? 0;
                model.NitrogenStandard = Math.Round(nitrogen / 100, 6);
                decimal phosphate = (phosphateStandardFor100PercentOccupancy * model.AverageOccupancy) ?? 0;
                model.PhosphateStandard = Math.Round(phosphate / 100, 6);

                model.OccupancyAndNitrogenOptions = (int)NMP.Commons.Enums.OccupancyNitrogenOptions.ChangeOccupancy;

            }
            //Calculation end

            SetReportDataToSession(model);
            if (model.IsLivestockCheckAnswer && !model.IsLivestockGroupChange)
            {
                return RedirectToAction(_livestockCheckAnswerAction, new {sessionId = model.SessionId});
            }

            return RedirectToAction(_livestockCheckAnswerAction, new {sessionId = model.SessionId});
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in Occupancy() post action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["ErrorOnOccupancy"] = ex.Message;
            return View(model);
        }
    }

    private void UpdateNumericValidationError(
    string propertyName,
    string fieldLabel,
    string resourceLabel, int minValue, int maxValue)
    {
        var modelState = ModelState[propertyName];

        if (modelState?.Errors.Count > 0)
        {
            var errorMessage = modelState.Errors[0].ErrorMessage;

            var numericError = string.Format(
                Resource.lblEnterNumericValue,
                modelState.RawValue,
                resourceLabel);

            if (errorMessage.Equals(numericError))
            {
                modelState.Errors.Clear();

                modelState.Errors.Add(new ModelError(
                    string.Format(
                        Resource.MsgEnterValueInBetween,
                        fieldLabel,
                        minValue,
                        maxValue)));
            }
        }
    }
    [HttpGet]
    public IActionResult NitrogenStandard(Guid? sessionId)
    {
        _logger.LogTrace("Report Controller : NitrogenStandard() action called");
        ReportViewModel? model = GetReportDataFromSession(sessionId);
        if (model == null)
        {
            return RedirectToAction(_farmListAction, "Farm", new {sessionId});
        }

        BindNMPTFarmIdAndNameForNavigation(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> NitrogenStandard(ReportViewModel model)
    {
        _logger.LogTrace("Report Controller : NitrogenStandard() post action called");
        try
        {
            if (model.NitrogenStandard == null)
            {
                ModelState.AddModelError(_nitrogenStandard, Resource.MsgEnterTheNitrogenStandardPerAnimal);
            }
            else if (model.NitrogenStandard < 0 || model.NitrogenStandard > 9999)
            {
                ModelState.AddModelError(_nitrogenStandard, Resource.MsgEnterAValueBetween0And9999);
            }
            if (!ModelState.IsValid)
            {
                var nitrogenError = ModelState[_nitrogenStandard]?.Errors.Count > 0 ?
                            ModelState[_nitrogenStandard]?.Errors[0].ErrorMessage.ToString() : null;

                if (nitrogenError != null && nitrogenError.Equals(string.Format(Resource.lblEnterNumericValue, ModelState[_nitrogenStandard]?.RawValue, Resource.lblNitrogenStandardForError)))
                {
                    ModelState[_nitrogenStandard]?.Errors.Clear();
                    ModelState[_nitrogenStandard]?.Errors.Add(Resource.MsgEnterAValueBetween0And9999);
                }
            }
            BindNMPTFarmIdAndNameForNavigation(model);
            (List<LivestockTypeResponse> livestockTypes, _) = await _reportLogic.FetchLivestockTypesByGroupId(model.LivestockGroupId ?? 0);
            if (!ModelState.IsValid)
            {
                var livestock = livestockTypes.FirstOrDefault(x => x.ID == model.LivestockTypeId);
                model.NitrogenStandard = livestock?.NByUnit;
                model.AverageOccupancy = Convert.ToInt32(livestock?.Occupancy ?? 0);
                model.PhosphateStandard = livestock?.P2O5;
                return View(model);
            }

            var defaultNitrogenStandard = livestockTypes.FirstOrDefault(x => x.ID == model.LivestockTypeId)?.NByUnit;
            if (model.NitrogenStandard != defaultNitrogenStandard)
            {
                model.OccupancyAndNitrogenOptions = (int)NMP.Commons.Enums.OccupancyNitrogenOptions.ChangeNitrogen;
            }
            SetReportDataToSession(model);

            if (model.IsLivestockCheckAnswer && !model.IsLivestockGroupChange)
            {
                return RedirectToAction(_livestockCheckAnswerAction, new {sessionId = model.SessionId});
            }

            return RedirectToAction(_livestockCheckAnswerAction, new {sessionId = model.SessionId});
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in NitrogenStandard() post action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["ErrorOnNitrogenStandard"] = ex.Message;
            return View(model);
        }
    }

    private static decimal CalculateAverageNumberForYear(ReportViewModel model)
    {
        decimal averageNumberForYear = 0;
        if (model.LivestockNumberQuestion == (int)NMP.Commons.Enums.LivestockNumberQuestion.ANumberForEachMonth)
        {
            int sumOfEachMonth = (model.NumbersInJanuary ?? 0) + (model.NumbersInFebruary ?? 0) +
                                 (model.NumbersInMarch ?? 0) + (model.NumbersInApril ?? 0) +
                                 (model.NumbersInMay ?? 0) + (model.NumbersInJune ?? 0) +
                                 (model.NumbersInJuly ?? 0) + (model.NumbersInAugust ?? 0) +
                                 (model.NumbersInSeptember ?? 0) + (model.NumbersInOctober ?? 0) +
                                 (model.NumbersInNovember ?? 0) + (model.NumbersInDecember ?? 0);

            averageNumberForYear = (sumOfEachMonth / 12.0m);
        }
        else if (model.LivestockNumberQuestion == (int)NMP.Commons.Enums.LivestockNumberQuestion.AverageNumberForTheYear)
        {
            averageNumberForYear = model.AverageNumber ?? 0;
        }
        else
        {
            averageNumberForYear = (model.AverageNumberOfPlaces ?? 0);
        }

        return averageNumberForYear;
    }



    private (bool flowControl, IActionResult? value) RedirectErrorMsgForLivestockCheckAnswer(ReportViewModel model, Exception ex, int cattle, int sheep, int goatsDeerOrHorses)
    {
        if (model.LivestockGroupId == cattle || model.LivestockGroupId == sheep || model.LivestockGroupId == goatsDeerOrHorses)
        {
            if (model.LivestockNumberQuestion == (int)NMP.Commons.Enums.LivestockNumberQuestion.AverageNumberForTheYear)
            {
                TempData["ErrorOnAverageNumber"] = ex.Message;
                return (flowControl: false, value: RedirectToAction(_averageNumber, new { sessionId = model.SessionId }));
            }
            else if (model.LivestockNumberQuestion == (int)NMP.Commons.Enums.LivestockNumberQuestion.ANumberForEachMonth)
            {
                TempData["ErrorOnLivestockNumbersMonthly"] = ex.Message;
                return (flowControl: false, value: RedirectToAction("LivestockNumbersMonthly", new { sessionId = model.SessionId }));
            }
        }
        else
        {
            if (model.IsGrasslandDerogation == false)
            {
                if (model.OccupancyAndNitrogenOptions == (int)OccupancyNitrogenOptions.ChangeOccupancy)
                {
                    TempData["ErrorOnOccupancy"] = ex.Message;
                    return (flowControl: false, value: RedirectToAction(_occupancy, new { sessionId = model.SessionId }));
                }
                else if (model.OccupancyAndNitrogenOptions == (int)OccupancyNitrogenOptions.ChangeNitrogen)
                {
                    TempData["ErrorOnNitrogenStandard"] = ex.Message;
                    return (flowControl: false, value: RedirectToAction(_nitrogenStandard, new { sessionId = model.SessionId }));
                }
                else if (model.OccupancyAndNitrogenOptions == (int)OccupancyNitrogenOptions.UseDefault)
                {
                    TempData["ErrorOnOccupancyAndStandard"] = ex.Message;
                    return (flowControl: false, value: RedirectToAction(_occupancyAndStandard, new { sessionId = model.SessionId }));
                }
            }
            else
            {
                TempData["ErrorOnNitrogenStandard"] = ex.Message;
                return (flowControl: false, value: RedirectToAction(_nitrogenStandard, new { sessionId = model.SessionId }));
            }
        }

        return (flowControl: true, value: null);
    }

    private void BindViewBegForIsDataChangeLivestockCheckAnswer(ReportViewModel model)
    {
        var previousModel = _reportLogic.GetLivestockDataFromSession(model.SessionId);

        bool isDataChanged = false;

        if (previousModel != null)
        {
            string oldJson = JsonConvert.SerializeObject(previousModel);
            string newJson = JsonConvert.SerializeObject(model);

            isDataChanged = !string.Equals(oldJson, newJson, StringComparison.Ordinal);
        }
        ViewBag.IsDataChange = isDataChanged;
    }

    private static void BindOccupancyAndNitrogenOptionsForLivestockCheckAnswer(ReportViewModel model, int? defaultOccupancy, decimal? defaultNitrogenStandard)
    {
        if (model.AverageOccupancy != defaultOccupancy || model.NitrogenStandard != defaultNitrogenStandard)
        {
            if (model.AverageOccupancy != defaultOccupancy)
            {
                model.OccupancyAndNitrogenOptions = (int)NMP.Commons.Enums.OccupancyNitrogenOptions.ChangeOccupancy;
            }
            else
            {
                model.OccupancyAndNitrogenOptions = (int)NMP.Commons.Enums.OccupancyNitrogenOptions.ChangeNitrogen;
            }
        }
        else
        {
            if (model.OccupancyAndNitrogenOptions == null && !string.IsNullOrWhiteSpace(model.EncryptedNLLivestockID))
            {
                model.OccupancyAndNitrogenOptions = (int)NMP.Commons.Enums.OccupancyNitrogenOptions.UseDefault;
            }
        }
    }
    private static int? BindDefaultOccupancy(ReportViewModel model, List<LivestockTypeResponse> livestockTypes, int? defaultOccupancy)
    {
        if (livestockTypes.FirstOrDefault(x => x.ID == model.LivestockTypeId)?.Occupancy != null)
        {
            var livestockType = livestockTypes.FirstOrDefault(x => x.ID == model.LivestockTypeId);
            defaultOccupancy = (int)(livestockType?.Occupancy ?? 0);
        }

        return defaultOccupancy;
    }

    private static void BindLivestockForUpdate(ReportViewModel model, int cattle, int sheep, int goatsDeerOrHorses)
    {
        if (model.LivestockGroupId == cattle || model.LivestockGroupId == sheep || model.LivestockGroupId == goatsDeerOrHorses)
        {
            if (model.NumbersInJanuary == null && model.NumbersInFebruary == null && model.NumbersInMarch == null &&
            model.NumbersInApril == null && model.NumbersInMay == null && model.NumbersInJune == null &&
            model.NumbersInJuly == null && model.NumbersInAugust == null && model.NumbersInSeptember == null &&
            model.NumbersInOctober == null && model.NumbersInNovember == null && model.NumbersInDecember == null)
            {
                model.LivestockNumberQuestion = (int)NMP.Commons.Enums.LivestockNumberQuestion.AverageNumberForTheYear;
            }
            else
            {
                model.LivestockNumberQuestion = (int)NMP.Commons.Enums.LivestockNumberQuestion.ANumberForEachMonth;
            }
        }
        else
        {
            model.AverageNumberOfPlaces = model.AverageNumber;
            model.AverageNumber = null;
            model.LivestockNumberQuestion = null;

        }
    }

    private async Task<Error> BindNutrientsLoadingLiveStockDataForCheckAnswer(ReportViewModel model, Error error, int decryptedLivestockId)
    {
        (NutrientsLoadingLiveStock nutrientsLoadingLiveStock, error) = await _reportLogic.FetchNutrientsLoadingLiveStockByIdAsync(decryptedLivestockId);
        if (nutrientsLoadingLiveStock != null)
        {
            model.FarmId = nutrientsLoadingLiveStock.FarmID;
            model.Year = nutrientsLoadingLiveStock.CalendarYear;
            model.LivestockTypeId = nutrientsLoadingLiveStock.LiveStockTypeID;
            model.AverageNumber = nutrientsLoadingLiveStock.Units;
            model.NitrogenStandard = nutrientsLoadingLiveStock.NByUnit;
            model.AverageOccupancy = nutrientsLoadingLiveStock.Occupancy;
            model.PhosphateStandard = nutrientsLoadingLiveStock.PByUnit;
            model.NumbersInJanuary = nutrientsLoadingLiveStock.Jan;
            model.NumbersInFebruary = nutrientsLoadingLiveStock.Feb;
            model.NumbersInMarch = nutrientsLoadingLiveStock.Mar;
            model.NumbersInApril = nutrientsLoadingLiveStock.Apr;
            model.NumbersInMay = nutrientsLoadingLiveStock.May;
            model.NumbersInJune = nutrientsLoadingLiveStock.June;
            model.NumbersInJuly = nutrientsLoadingLiveStock.July;
            model.NumbersInAugust = nutrientsLoadingLiveStock.Aug;
            model.NumbersInSeptember = nutrientsLoadingLiveStock.Sep;
            model.NumbersInOctober = nutrientsLoadingLiveStock.Oct;
            model.NumbersInNovember = nutrientsLoadingLiveStock.Nov;
            model.NumbersInDecember = nutrientsLoadingLiveStock.Dec;
        }

        return error;
    }

    [HttpGet]
    public async Task<IActionResult> LivestockCheckAnswer(string? livestockId,Guid? sessionId)
    {
        _logger.LogTrace("Report Controller : AverageNumber() action called");
        ReportViewModel? model = GetReportDataFromSession(sessionId);
        if (model == null)
        {
            return RedirectToAction(_farmListAction, "Farm", new {sessionId});
        }
        Error? error = null;
        try
        {
            BindNMPTFarmIdAndNameForNavigation(model);
            model.IsLivestockTypeChange = false;
            var cattle = (int)NMP.Commons.Enums.LivestockGroup.Cattle;
            var sheep = (int)NMP.Commons.Enums.LivestockGroup.Sheep;
            var goatsDeerOrHorses = (int)NMP.Commons.Enums.LivestockGroup.GoatsDeerOrHorses;
            if (!string.IsNullOrWhiteSpace(livestockId))
            {
                model.EncryptedNLLivestockID = livestockId;
                int decryptedLivestockId = Convert.ToInt32(_reportDataProtector.Unprotect(livestockId));
                error = await BindNutrientsLoadingLiveStockDataForCheckAnswer(model, error, decryptedLivestockId);

                (List<LivestockTypeResponse> livestockList, error) = await _reportLogic.FetchLivestockTypes();
                if (livestockList.Count > 0)
                {
                    model.LivestockGroupId = livestockList.Where(x => x.ID == model.LivestockTypeId).Select(x => x.LivestockGroupID).FirstOrDefault();
                }
                BindLivestockForUpdate(model, cattle, sheep, goatsDeerOrHorses);

                (CommonResponse livestockGroup, error) = await _reportLogic.FetchLivestockGroupById(model.LivestockGroupId ?? 0);
                if (!string.IsNullOrWhiteSpace(error?.Message))
                {
                    TempData["ErrorOnManageLivestock"] = error.Message;
                    return View(model);
                }
                model.LivestockGroupName = livestockGroup.Name;

                (List<LivestockTypeResponse> livestockType, error) = await _reportLogic.FetchLivestockTypesByGroupId(model.LivestockGroupId ?? 0);

                model.LivestockTypeName = GetLivestockTypeName(livestockType.FirstOrDefault(x => x.ID == model.LivestockTypeId), IsScotland(model));

                SetReportDataToSession(model);
            }

            BindViewBegForLivestockCheckAnswer(model);
            (List<NutrientsLoadingLiveStockViewModel> nutrientsLoadingLiveStockList, error) = await _reportLogic.FetchLivestockByFarmIdAndYear(model.FarmId.Value, model.Year ?? 0, IsScotland(model));
            ViewBag.LiveStockList = nutrientsLoadingLiveStockList;

            decimal totalNProduced = 0;
            decimal totalPProduced = 0;
            decimal averageNumberForYear = CalculateAverageNumberForYear(model);
            decimal averageNumberForYearRoundOfValue = averageNumberForYear;


            totalNProduced = Math.Round(averageNumberForYearRoundOfValue * (model.NitrogenStandard ?? 0), 0);
            totalPProduced = Math.Round(averageNumberForYearRoundOfValue * (model.PhosphateStandard ?? 0), 0);

            ViewBag.TotalNProduced = totalNProduced;
            ViewBag.TotalPProduced = totalPProduced;
            model.IsLivestockCheckAnswer = true;
            model.IsLivestockGroupChange = false;

            (List<LivestockTypeResponse> livestockTypes, error) = await _reportLogic.FetchLivestockTypesByGroupId(model.LivestockGroupId ?? 0);
            int? defaultOccupancy = 0;
            defaultOccupancy = BindDefaultOccupancy(model, livestockTypes, defaultOccupancy);
            var defaultNitrogenStandard = livestockTypes.FirstOrDefault(x => x.ID == model.LivestockTypeId)?.NByUnit;

            if (!string.IsNullOrWhiteSpace(livestockId))
            {
                BindOccupancyAndNitrogenOptionsForLivestockCheckAnswer(model, defaultOccupancy, defaultNitrogenStandard);
            }

            SetReportDataToSession(model);

            if (!string.IsNullOrWhiteSpace(livestockId))
            {
                _reportLogic.SetLivestockDataToSession(model);
            }
            BindViewBegForIsDataChangeLivestockCheckAnswer(model);
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in AverageNumber() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            var cattle = (int)Enums.LivestockGroup.Cattle;
            var sheep = (int)NMP.Commons.Enums.LivestockGroup.Sheep;
            var goatsDeerOrHorses = (int)NMP.Commons.Enums.LivestockGroup.GoatsDeerOrHorses;
            (bool flowControl, IActionResult? value) = RedirectErrorMsgForLivestockCheckAnswer(model, ex, cattle, sheep, goatsDeerOrHorses);
            if (!flowControl && value != null)
            {
                return value;
            }
        }
        return View(model);
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> LivestockCheckAnswer(ReportViewModel model)
    {
        _logger.LogTrace("Report Controller : LivestockCheckAnswer() post action called");
        Error? error = new Error();
        BindNMPTFarmIdAndNameForNavigation(model);
        try
        {
            var cattle = (int)NMP.Commons.Enums.LivestockGroup.Cattle;
            var pigs = (int)NMP.Commons.Enums.LivestockGroup.Pigs;
            var poultry = (int)NMP.Commons.Enums.LivestockGroup.Poultry;
            var sheep = (int)NMP.Commons.Enums.LivestockGroup.Sheep;
            var goatsDeerOrHorses = (int)NMP.Commons.Enums.LivestockGroup.GoatsDeerOrHorses;
            (List<NutrientsLoadingLiveStockViewModel> nutrientsLoadingLiveStockList, error) = await _reportLogic.FetchLivestockByFarmIdAndYear(model.FarmId.Value, model.Year ?? 0, IsScotland(model));
            ViewBag.LiveStockList = nutrientsLoadingLiveStockList;
            ValidationForLivestockCheckAnswerProperties(model, cattle, pigs, poultry, sheep, goatsDeerOrHorses);

            if (!ModelState.IsValid)
            {
                BindViewBegForLivestockCheckAnswer(model);
                return View(model);
            }
            decimal totalNProduced = 0;
            decimal totalPProduced = 0;

            decimal averageNumberForYear = CalculateAverageNumberForYear(model);
            decimal averageNumberForYearRoundOfValue = Math.Round(averageNumberForYear, 1);

            BindTotalNProducedAndPProduced(model, cattle, sheep, goatsDeerOrHorses, out totalNProduced, out totalPProduced, averageNumberForYearRoundOfValue);

            var nutrientsLoadingLiveStock = new NutrientsLoadingLiveStock()
            {
                ID = !string.IsNullOrWhiteSpace(model.EncryptedNLLivestockID) ? Convert.ToInt32(_reportDataProtector.Unprotect(model.EncryptedNLLivestockID)) : null,
                FarmID = model.FarmId,
                CalendarYear = model.Year,
                LiveStockTypeID = model.LivestockTypeId,
                Units = averageNumberForYear,
                NByUnit = model.NitrogenStandard,
                TotalNProduced = totalNProduced,
                Occupancy = model.AverageOccupancy,
                PByUnit = model.PhosphateStandard,
                TotalPProduced = (int)totalPProduced,
                Jan = model.NumbersInJanuary,
                Feb = model.NumbersInFebruary,
                Mar = model.NumbersInMarch,
                Apr = model.NumbersInApril,
                May = model.NumbersInMay,
                June = model.NumbersInJune,
                July = model.NumbersInJuly,
                Aug = model.NumbersInAugust,
                Sep = model.NumbersInSeptember,
                Oct = model.NumbersInOctober,
                Nov = model.NumbersInNovember,
                Dec = model.NumbersInDecember
            };


            if (string.IsNullOrWhiteSpace(model.EncryptedNLLivestockID))
            {
                (_, error) = await _reportLogic.AddNutrientsLoadingLiveStockAsync(nutrientsLoadingLiveStock);
            }
            else
            {
                (_, error) = await _reportLogic.UpdateNutrientsLoadingLiveStockAsync(nutrientsLoadingLiveStock);
            }
            if (!string.IsNullOrWhiteSpace(error?.Message))
            {
                TempData["ErrorOnLivestockCheckAnswer"] = error.Message;
                return RedirectToAction(_livestockCheckAnswerAction, new {sessionId = model.SessionId});
            }
            else
            {
                bool success = true;
                string successMsg = string.IsNullOrWhiteSpace(model.EncryptedNLLivestockID) ? Resource.lblYouHaveAddedLivestock : Resource.lblYouHaveUpdatedLivestock;

                string tabId = BindTabIdForLivestock(model);
                return RedirectToAction(
                       actionName: _manageLivestockAction,
                       controllerName: _report,
                       routeValues: new
                       {
                           q = model.EncryptedFarmId,
                           sessionId = model.SessionId,
                           y = model.EncryptedHarvestYear,
                           r = _reportDataProtector.Protect(successMsg),
                           s = _reportDataProtector.Protect(success.ToString())
                       },
                       fragment: tabId
                   );
            }
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in LivestockCheckAnswer() post action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["ErrorOnLivestockCheckAnswer"] = ex.Message;
            return View(model);
        }
    }

    private static void BindTotalNProducedAndPProduced(ReportViewModel model, int cattle, int sheep, int goatsDeerOrHorses, out decimal totalNProduced, out decimal totalPProduced, decimal averageNumberForYearRoundOfValue)
    {
        if (model.LivestockGroupId == cattle || model.LivestockGroupId == sheep || model.LivestockGroupId == goatsDeerOrHorses)
        {
            totalNProduced = Math.Round(averageNumberForYearRoundOfValue * model.NitrogenStandard ?? 0);
            totalPProduced = Math.Round(averageNumberForYearRoundOfValue * model.PhosphateStandard ?? 0);
        }
        else
        {
            totalNProduced = Math.Round(averageNumberForYearRoundOfValue * (model.NitrogenStandard ?? 0));
            totalPProduced = Math.Round(averageNumberForYearRoundOfValue * model.PhosphateStandard ?? 0);
        }
    }

    private static string BindTabIdForLivestock(ReportViewModel model)
    {
        var tabId = "";
        if (model.LivestockGroupId == (int)NMP.Commons.Enums.LivestockGroup.Cattle)
        {
            tabId = "cattle";
        }
        else if (model.LivestockGroupId == (int)NMP.Commons.Enums.LivestockGroup.Pigs)
        {
            tabId = "pigs";
        }
        else if (model.LivestockGroupId == (int)NMP.Commons.Enums.LivestockGroup.Poultry)
        {
            tabId = "poultry";
        }
        else if (model.LivestockGroupId == (int)NMP.Commons.Enums.LivestockGroup.Sheep)
        {
            tabId = "sheep";
        }
        else if (model.LivestockGroupId == (int)NMP.Commons.Enums.LivestockGroup.GoatsDeerOrHorses)
        {
            tabId = "goatsDeerAndHorses";
        }

        return tabId;
    }

    private void BindViewBegForLivestockCheckAnswer(ReportViewModel model)
    {
        if (model.LivestockGroupId != (int)Enums.LivestockGroup.GoatsDeerOrHorses)
        {
            ViewBag.LivestockCategoryForLivestockNumber = model.LivestockGroupName.ToLower();
            ViewBag.LivestockCategory = model.LivestockGroupName;
        }
        else
        {
            ViewBag.LivestockCategoryForLivestockNumber = Resource.lblLivestock;
            string groupName = model.LivestockTypeName.Split(' ', StringSplitOptions.RemoveEmptyEntries)[0].Trim(',').ToLower();
            if (!string.IsNullOrWhiteSpace(groupName) && (groupName.Equals(Resource.lblGoat) || groupName.Equals(Resource.lblHorse)))
            {
                groupName = groupName + "s";
            }
            ViewBag.LivestockCategory = groupName;
        }
    }

    private void ValidationForLivestockCheckAnswerProperties(ReportViewModel model, int cattle, int pigs, int poultry, int sheep, int goatsDeerOrHorses)
    {
        if (model.LivestockGroupId == null)
        {
            ModelState.AddModelError("LivestockGroupId", string.Format(Resource.MsgLivestockGroupNotSet, model.Year));
        }
        if (model.LivestockTypeId == null)
        {
            ModelState.AddModelError("LivestockTypeId", string.Format(Resource.MsgLivestockTypeNotSet, model.Year));
        }
        if (model.LivestockGroupId == cattle || model.LivestockGroupId == sheep || model.LivestockGroupId == goatsDeerOrHorses)
        {
            if (model.LivestockNumberQuestion == null)
            {
                ModelState.AddModelError(_livestockNumberQuestion, Resource.MsgLivestockNumberQuestionNotSet);
            }
            else
            {
                ValidationForLivestockNumberQuestionLivestockCheckAnswer(model);
            }
        }
        if (model.LivestockGroupId == pigs || model.LivestockGroupId == poultry)
        {
            ValidationAveragePropertiesForLivestockCheckAnswer(model);
        }
    }

    private void ValidationAveragePropertiesForLivestockCheckAnswer(ReportViewModel model)
    {
        if (model.AverageNumberOfPlaces == null)
        {
            ModelState.AddModelError("AverageNumberOfPlaces", string.Format(Resource.MsgAverageNumberOfPlacesNotSet, model.Year));
        }
        if (model.AverageOccupancy == null)
        {
            ModelState.AddModelError("AverageOccupancy", Resource.MsgAverageOccupancyNotSet);
        }
        if (model.NitrogenStandard == null)
        {
            ModelState.AddModelError(_nitrogenStandard, Resource.MsgNitrogenStandardPer1000PlacesNotSet);
        }
    }

    private void ValidationForLivestockNumberQuestionLivestockCheckAnswer(ReportViewModel model)
    {
        if (model.LivestockNumberQuestion == (int)NMP.Commons.Enums.LivestockNumberQuestion.ANumberForEachMonth)
        {
            if (model.NumbersInJanuary == null &&
                model.NumbersInFebruary == null &&
                model.NumbersInMarch == null &&
                model.NumbersInApril == null &&
                model.NumbersInMay == null &&
                model.NumbersInJune == null &&
                model.NumbersInJuly == null &&
                model.NumbersInAugust == null &&
                model.NumbersInSeptember == null &&
                model.NumbersInOctober == null &&
                model.NumbersInNovember == null &&
                model.NumbersInDecember == null)
            {
                ModelState.AddModelError(_numberInJanuary, string.Format(Resource.MsgNumbersForEachMonthNotSet, model.LivestockGroupName, Resource.lblJanuary, model.Year));
            }

        }
        else
        {
            if (model.AverageNumber == null)
            {
                ModelState.AddModelError(_averageNumber, string.Format(Resource.MsgAverageNumberNotSet, model.Year));
            }
        }
    }

    [HttpGet]
    public async Task<IActionResult> ManageLivestock(string q, string y, string r, string s, string? t,Guid? sessionId)
    {
        _logger.LogTrace($"Report Controller : ManageLivestock() action called");
        ReportViewModel model = new ReportViewModel();
       
        _reportLogic.RemoveLivestockDataFromSession(sessionId);
        model.SessionId = sessionId ?? model.SessionId;

        if (!string.IsNullOrWhiteSpace(q))
        {
            model = BindIsManageImportExportViewBegForManageLivestock(model);

            model.EncryptedId = null;
            model.IsComingFromSuccessMsg = false;
            int decryptedFarmId = Convert.ToInt32(_farmDataProtector.Unprotect(q));
            (FarmResponse? farm, Error? error) = await _farmLogic.FetchFarmByIdAsync(decryptedFarmId);
            if (!string.IsNullOrWhiteSpace(error?.Message))
            {
                TempData[_error] = error.Message;
                return RedirectToAction(_farmSummaryAction, "Farm", new { q = q, sessionId });
            }
            BindingSuccessMsgForManageLivestock(y, r, s, t, model);
            model.FarmName = farm.Name;
            model.FarmId = decryptedFarmId;
            model.EncryptedFarmId = q;
            if (!string.IsNullOrWhiteSpace(y))
            {
                model.Year = Convert.ToInt32(_farmDataProtector.Unprotect(y));
                model.EncryptedHarvestYear = y;
            }
            (List<NutrientsLoadingLiveStockViewModel> nutrientsLoadingLiveStockList, error) = await _reportLogic.FetchLivestockByFarmIdAndYear(decryptedFarmId, model.Year ?? 0, IsScotland(model));

            if (string.IsNullOrWhiteSpace(error?.Message))
            {
                if (nutrientsLoadingLiveStockList != null && nutrientsLoadingLiveStockList.Count > 0)
                {
                    error = await BindDataForManageLivestock(model, error, nutrientsLoadingLiveStockList);
                }
                else
                {
                    model.IsManageLivestock = false;
                    SetReportDataToSession(model);
                    return RedirectToAction(_isAnyLivestockNumber, new { sessionId = sessionId });
                }
            }

            SetReportDataToSession(model);
        }
        BindNMPTFarmIdAndNameForNavigation(model);
        if (!string.IsNullOrWhiteSpace(y))
        {
            model.Year = Convert.ToInt32(_farmDataProtector.Unprotect(y));
            model.EncryptedHarvestYear = y;
        }

        model.IsManageLivestock = true;
        SetReportDataToSession(model);
        return View(model);
    }

    private ReportViewModel BindIsManageImportExportViewBegForManageLivestock(ReportViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.IsComingFromImportExportOverviewPage))
        {
            model = ResetReportDataFromSession(true,model.SessionId);
            SetReportDataToSession(model);
            ViewBag.IsManageImportExport = _reportDataProtector.Protect(Resource.lblTrue);
        }

        return model;
    }

    private async Task<Error?> BindDataForManageLivestock(ReportViewModel model, Error? error, List<NutrientsLoadingLiveStockViewModel> nutrientsLoadingLiveStockList)
    {
        (List<CommonResponse> livestockGroups, error) = await _reportLogic.FetchLivestockGroupList();
        if (livestockGroups?.Count > 0)
        {
            var livestockDict = livestockGroups.Where(x => x != null).ToDictionary(x => x.Id, x => x);

            int? cattleLivestockId = livestockDict.TryGetValue((int)NMP.Commons.Enums.LivestockGroup.Cattle, out var cattle) ? cattle.Id : (int?)null;

            int? pigsLivestockId = livestockDict.TryGetValue((int)NMP.Commons.Enums.LivestockGroup.Pigs, out var pigs)
                ? pigs.Id : (int?)null;

            int? poultryLivestockId = livestockDict.TryGetValue((int)NMP.Commons.Enums.LivestockGroup.Poultry, out var poultry) ? poultry.Id : (int?)null;

            int? sheepLivestockId = livestockDict.TryGetValue((int)NMP.Commons.Enums.LivestockGroup.Sheep, out var sheep)
                ? sheep.Id : (int?)null;

            int? goatsDeerOrHorsesLivestockId = livestockDict.TryGetValue((int)NMP.Commons.Enums.LivestockGroup.GoatsDeerOrHorses, out var goats)
                ? goats.Id : (int?)null;

            (List<LivestockTypeResponse> cattleLivestockTypes, error) = await _reportLogic.FetchLivestockTypesByGroupId(cattleLivestockId ?? 0);

            (List<LivestockTypeResponse> pigsLivestockTypes, error) = await _reportLogic.FetchLivestockTypesByGroupId(pigsLivestockId ?? 0);

            (List<LivestockTypeResponse> poultryLivestockTypes, error) = await _reportLogic.FetchLivestockTypesByGroupId(poultryLivestockId ?? 0);

            (List<LivestockTypeResponse> sheepLivestockTypes, error) = await _reportLogic.FetchLivestockTypesByGroupId(sheepLivestockId ?? 0);

            (List<LivestockTypeResponse> goatsDeerOrHorsesLivestockTypes, error) = await _reportLogic.FetchLivestockTypesByGroupId(goatsDeerOrHorsesLivestockId ?? 0);

            var cattleTypeDict = cattleLivestockTypes.ToDictionary(x => x.ID);
            var pigsTypeDict = pigsLivestockTypes.ToDictionary(x => x.ID);
            var poultryTypeDict = poultryLivestockTypes.ToDictionary(x => x.ID);
            var sheepTypeDict = sheepLivestockTypes.ToDictionary(x => x.ID);
            var goatsDeerOrHorsesTypeDict = goatsDeerOrHorsesLivestockTypes.ToDictionary(x => x.ID);

            BindLivestockListInViewBegForManageLivestock(model, nutrientsLoadingLiveStockList, cattleTypeDict, pigsTypeDict, poultryTypeDict, sheepTypeDict, goatsDeerOrHorsesTypeDict);
        }

        return error;
    }

    private void BindLivestockListInViewBegForManageLivestock(ReportViewModel model, List<NutrientsLoadingLiveStockViewModel> nutrientsLoadingLiveStockList, Dictionary<int, LivestockTypeResponse> cattleTypeDict, Dictionary<int, LivestockTypeResponse> pigsTypeDict, Dictionary<int, LivestockTypeResponse> poultryTypeDict, Dictionary<int, LivestockTypeResponse> sheepTypeDict, Dictionary<int, LivestockTypeResponse> goatsDeerOrHorsesTypeDict)
    {
        bool isScotland = IsScotland(model);
        ViewBag.CattleList = nutrientsLoadingLiveStockList
            .Where(x => x.CalendarYear == model.Year && cattleTypeDict.ContainsKey(x.LiveStockTypeID ?? 0))
            .Select(x => new
            {
                EncryptedID = _reportDataProtector.Protect(x.ID.ToString()),
                LivestockTypeName = GetLivestockTypeName(cattleTypeDict[x.LiveStockTypeID ?? 0], isScotland),
                x.Units,
                x.NByUnit,
                x.TotalNProduced,
                x.PByUnit,
                x.TotalPProduced
            })
            .ToList();

        ViewBag.PigsList = nutrientsLoadingLiveStockList
            .Where(x => x.CalendarYear == model.Year && pigsTypeDict.ContainsKey(x.LiveStockTypeID ?? 0))
            .Select(x => new
            {
                EncryptedID = _reportDataProtector.Protect(x.ID.ToString()),
                LivestockTypeName = GetLivestockTypeName(pigsTypeDict[x.LiveStockTypeID ?? 0], isScotland),
                x.Units,
                x.Occupancy,
                x.NByUnit,
                x.TotalNProduced,
                x.PByUnit,
                x.TotalPProduced
            })
            .ToList();

        ViewBag.PoultryList = nutrientsLoadingLiveStockList
            .Where(x => x.CalendarYear == model.Year && poultryTypeDict.ContainsKey(x.LiveStockTypeID ?? 0))
            .Select(x => new
            {
                EncryptedID = _reportDataProtector.Protect(x.ID.ToString()),
                LivestockTypeName = GetLivestockTypeName(poultryTypeDict[x.LiveStockTypeID ?? 0], isScotland),
                x.Units,
                x.Occupancy,
                x.NByUnit,
                x.TotalNProduced,
                x.PByUnit,
                x.TotalPProduced
            })
            .ToList();

        ViewBag.SheepList = nutrientsLoadingLiveStockList
            .Where(x => x.CalendarYear == model.Year && sheepTypeDict.ContainsKey(x.LiveStockTypeID ?? 0))
            .Select(x => new
            {
                EncryptedID = _reportDataProtector.Protect(x.ID.ToString()),
                LivestockTypeName = GetLivestockTypeName(sheepTypeDict[x.LiveStockTypeID ?? 0], isScotland),
                x.Units,
                x.NByUnit,
                x.TotalNProduced,
                x.PByUnit,
                x.TotalPProduced
            })
            .ToList();

        ViewBag.GoatsDeerAndHorsesList = nutrientsLoadingLiveStockList
            .Where(x => x.CalendarYear == model.Year && goatsDeerOrHorsesTypeDict.ContainsKey(x.LiveStockTypeID ?? 0))
            .Select(x => new
            {
                EncryptedID = _reportDataProtector.Protect(x.ID.ToString()),
                LivestockTypeName = GetLivestockTypeName(goatsDeerOrHorsesTypeDict[x.LiveStockTypeID ?? 0], isScotland),
                x.Units,
                x.NByUnit,
                x.TotalNProduced,
                x.PByUnit,
                x.TotalPProduced
            })
            .ToList();
    }

    private void BindingSuccessMsgForManageLivestock(string y, string r, string s, string? t, ReportViewModel model)
    {
        if (!string.IsNullOrWhiteSpace(r))
        {
            TempData[_tempDataForSuccessMsg] = _reportDataProtector.Unprotect(r);
            if (!string.IsNullOrWhiteSpace(s) || !string.IsNullOrWhiteSpace(t))
            {
                ViewBag.isComingFromSuccessMsg = _reportDataProtector.Protect(Resource.lblTrue);
                if (!string.IsNullOrWhiteSpace(s))
                {
                    TempData["succesMsgContent2"] = Resource.lblAddAnotherLivestock;
                }
                if (!string.IsNullOrWhiteSpace(t))
                {
                    TempData["RemoveSuccessMsg"] = Resource.lblAddMoreLivestock;
                }
                TempData["succesMsgContent3"] =
                    (model.Country == (int)NMP.Commons.Enums.FarmCountry.Wales) ? string.Format(Resource.MsgSuccessForWalesLivestock, _farmDataProtector.Unprotect(y)) :
                    string.Format(Resource.lblCreateALivestockManureNitrogenFarmLimitReport, _farmDataProtector.Unprotect(y));
            }
        }
    }

    public IActionResult BackLivestockCheckAnswer(Guid? sessionId)
    {
        _logger.LogTrace($"Farm Controller : BackLivestockCheckAnswer() action called");
        ReportViewModel? model = GetReportDataFromSession(sessionId);
        if (model == null)
        {
            return RedirectToAction(_farmListAction, "Farm", new { sessionId });
        }
        model.IsLivestockCheckAnswer = false;
        SetReportDataToSession(model);

        var cattle = (int)NMP.Commons.Enums.LivestockGroup.Cattle;
        var sheep = (int)NMP.Commons.Enums.LivestockGroup.Sheep;
        var goatsDeerOrHorses = (int)NMP.Commons.Enums.LivestockGroup.GoatsDeerOrHorses;

        if (!string.IsNullOrWhiteSpace(model.EncryptedNLLivestockID))
        {
            return RedirectToAction(_manageLivestockAction, _report, new { q = model.EncryptedFarmId, y = _farmDataProtector.Protect(model.Year.Value.ToString()), sessionId = sessionId });
        }
        else
        {
            (bool flowControl, IActionResult value) = BackRedirectForLivestockCheckAnswer(model, cattle, sheep, goatsDeerOrHorses);
            if (!flowControl)
            {
                return value;
            }
        }

        return RedirectToAction(_averageNumber, new { sessionId = sessionId });
    }

    private (bool flowControl, IActionResult value) BackRedirectForLivestockCheckAnswer(ReportViewModel model, int cattle, int sheep, int goatsDeerOrHorses)
    {
        if (model.LivestockGroupId == cattle || model.LivestockGroupId == sheep || model.LivestockGroupId == goatsDeerOrHorses)
        {
            if (model.LivestockNumberQuestion == (int)NMP.Commons.Enums.LivestockNumberQuestion.AverageNumberForTheYear)
            {
                return (flowControl: false, value: RedirectToAction(_averageNumber, new { sessionId = model.SessionId }));
            }
            else if (model.LivestockNumberQuestion == (int)NMP.Commons.Enums.LivestockNumberQuestion.ANumberForEachMonth)
            {
                return (flowControl: false, value: RedirectToAction("LivestockNumbersMonthly", new { sessionId = model.SessionId }));
            }
        }
        else
        {
            if (model.OccupancyAndNitrogenOptions == (int)NMP.Commons.Enums.OccupancyNitrogenOptions.ChangeOccupancy)
            {
                return (flowControl: false, value: RedirectToAction(_occupancy, new { sessionId = model.SessionId }));
            }
            else if (model.OccupancyAndNitrogenOptions == (int)NMP.Commons.Enums.OccupancyNitrogenOptions.ChangeNitrogen)
            {
                return (flowControl: false, value: RedirectToAction(_nitrogenStandard, new { sessionId = model.SessionId }));
            }
            else if (model.OccupancyAndNitrogenOptions == (int)NMP.Commons.Enums.OccupancyNitrogenOptions.UseDefault)
            {
                return (flowControl: false, value: RedirectToAction(_occupancyAndStandard, new { sessionId = model.SessionId }));
            }
        }

        return (flowControl: true, value: null);
    }

    [HttpGet]
    public IActionResult Cancel(Guid? sessionId)
    {
        _logger.LogTrace("Report Controller : Cancel() action called");
        ReportViewModel? model = GetReportDataFromSession(sessionId);
        if (model == null)
        {
            return RedirectToAction(_farmListAction, "Farm", new { sessionId });
        }
        BindNMPTFarmIdAndNameForNavigation(model);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Cancel(ReportViewModel model)
    {
        _logger.LogTrace("Report Controller : Cancel() post action called");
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
            if (model.IsLivestockCheckAnswer)
            {
                return RedirectToAction(_livestockCheckAnswerAction, new { sessionId = model.SessionId });
            }
            else
            {
                return RedirectToAction(_livestockImportExportCheckAnswerAction, new { sessionId = model.SessionId });
            }
        }
        else
        {
            if (model.IsLivestockCheckAnswer)
            {
                ResetLivestockProperties(model);
                SetReportDataToSession(model);
                return RedirectForCancelLivestockCheckAnswer(model);
            }
            else
            {
                ResetImportExportProperties(model);
                ResetNutrients(model);
                SetReportDataToSession(model);
                return RedirectForImportExportCheckAnswer(model);
            }
        }
    }

    private static void ResetImportExportProperties(ReportViewModel model)
    {
        model.ImportExport = null;
        model.LivestockImportExportDate = null;
        model.ManureTypeId = null;
        model.ManureTypeName = null;
        model.DefaultFarmManureValueDate = null;
        model.DefaultNutrientValue = null;
        model.LivestockQuantity = null;
        model.ReceiverName = null;
        model.Postcode = null;
        model.Address1 = null;
        model.Address3 = null;
        model.Address2 = null;
        model.Address4 = null;
        model.Comment = null;
        model.IsImport = null;
        model.IsCheckAnswer = false;
        model.IsManureTypeChange = false;
        model.IsAnyLivestockImport = null;
        model.IsAnyLivestockExport = null;
        model.ManureGroupId = null;
        model.ManureGroupIdForFilter = null;
        model.ManureGroupName = null;
        model.ManureType = new ManureType();
    }

    private static void ResetLivestockProperties(ReportViewModel model)
    {
        model.LivestockGroupId = null;
        model.IsAnyLivestockNumber = null;
        model.LivestockTypeId = null;
        model.LivestockNumberQuestion = null;
        model.AverageNumber = null;
        model.NumbersInJanuary = null;
        model.NumbersInFebruary = null;
        model.NumbersInMarch = null;
        model.NumbersInApril = null;
        model.NumbersInMay = null;
        model.NumbersInJune = null;
        model.NumbersInJuly = null;
        model.NumbersInAugust = null;
        model.NumbersInSeptember = null;
        model.NumbersInOctober = null;
        model.NumbersInNovember = null;
        model.NumbersInDecember = null;
        model.AverageNumberOfPlaces = null;
        model.AverageOccupancy = null;
        model.NitrogenStandard = null;
        model.OccupancyAndNitrogenOptions = null;
        model.IsLivestockCheckAnswer = false;
    }

    private IActionResult RedirectForImportExportCheckAnswer(ReportViewModel model)
    {
        if (model.IsManageImportExport)
        {
            return RedirectToAction(_manageImportExportAction, _report, new { q = model.EncryptedFarmId, y = _farmDataProtector.Protect(model.Year.Value.ToString()), sessionId = model.SessionId });
        }
        else if (string.IsNullOrWhiteSpace(model.IsComingFromImportExportOverviewPage))
        {
            if (!model.IsCheckList)
            {
                return RedirectToAction(_farmSummaryAction, "Farm", new { Id = model.EncryptedFarmId, sessionId = model.SessionId });
            }
            else
            {
                return RedirectToAction(_livestockManureNitrogenReportChecklist, _report, new { sessionId = model.SessionId });
            }
        }
        else
        {
            return RedirectToAction("UpdateLivestockImportExport", _report, new { q = model.EncryptedFarmId, sessionId = model.SessionId });
        }
    }

    private IActionResult RedirectForCancelLivestockCheckAnswer(ReportViewModel model)
    {
        if (model.IsManageLivestock)
        {
            return RedirectToAction(_manageLivestockAction, _report, new { q = model.EncryptedFarmId, y = _farmDataProtector.Protect(model.Year.Value.ToString()), sessionId = model.SessionId });
        }
        else
        {
            return RedirectToAction(_livestockManureNitrogenReportChecklist, _report, new { sessionId = model.SessionId });
        }
    }

    private async Task<(bool flowControl, Error? error)> BindViewBegForManureGroup(ReportViewModel model)
    {
        (List<CommonResponse> manureGroup, Error? error) = await _mannerLogic.FetchManureGroupList();
        if (error != null)
        {
            return (false, error);
        }

        ViewBag.ManureGroups = manureGroup.OrderBy(x => x.SortOrder);
        (List<FarmManureTypeResponse> farmManureTypeList, error) = await _organicManureLogic.FetchFarmManureTypeByFarmId(model.FarmId ?? 0);
        if (error == null && farmManureTypeList.Count > 0)
        {
            var filteredFarmManureTypes = farmManureTypeList
            .Where(farmManureType => farmManureType.ManureTypeID == (int)NMP.Commons.Enums.ManureTypes.OtherLiquidMaterials ||
            farmManureType.ManureTypeID == (int)NMP.Commons.Enums.ManureTypes.OtherSolidMaterials)
            .ToList();
            if (filteredFarmManureTypes.Count > 0)
            {
                var selectListItems = filteredFarmManureTypes.Select(f => new SelectListItem
                {
                    Value = f.ManureTypeID.ToString(),
                    Text = f.ManureTypeName
                }).OrderBy(x => x.Text).ToList();
                ViewBag.FarmManureTypeList = selectListItems;
            }
        }

        return (flowControl: true, null);
    }

    [HttpGet]
    public async Task<IActionResult> ManureGroup(string? q,Guid? sessionId)
    {
        _logger.LogTrace("Report Controller : ManureGroup() action called");
        ReportViewModel? model = GetReportDataFromSession(sessionId);

        if (model == null)
        {
            return RedirectToAction(_farmListAction, "Farm", new { sessionId = sessionId });
        }
        BindNMPTFarmIdAndNameForNavigation(model);

        try
        {
            (bool flowControl, Error? error) = await BindViewBegForManureGroup(model);
            if (!flowControl && error != null)
            {
                TempData[_tempDataErrorOnImportExportOption] = error.Message;
                return RedirectToAction(_importExportOptionAction, new { sessionId = sessionId });
            }
            if (!string.IsNullOrWhiteSpace(q))
            {
                string import = _reportDataProtector.Unprotect(q);
                if (!string.IsNullOrWhiteSpace(import))
                {
                    if (import == Resource.lblImport)
                    {
                        model.IsImport = true;
                        model.ImportExport = (int)NMP.Commons.Enums.ImportExport.Import;
                    }
                    else
                    {
                        model.IsImport = false;
                        model.ImportExport = (int)NMP.Commons.Enums.ImportExport.Export;
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in ManureGroup() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);

            if (model.IsImport == null)
            {
                TempData[_tempDataErrorOnImportExportOption] = ex.Message;
                return RedirectToAction(_importExportOptionAction, new { sessionId = sessionId });
            }
            else
            {
                TempData[_tempDataManageImportExportError] = ex.Message;
                return RedirectToAction(_manageImportExportAction, new { sessionId = sessionId });
            }

        }
        return View(model);
    }
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ManureGroup(ReportViewModel model)
    {
        _logger.LogTrace("Report Controller : ManureGroup() post action called");
        try
        {
            if (model.ManureGroupIdForFilter == null)
            {
                ModelState.AddModelError("ManureGroupIdForFilter", Resource.MsgSelectAnOptionBeforeContinuing);
            }
            BindNMPTFarmIdAndNameForNavigation(model);
            Error? error = null;
            if (!ModelState.IsValid)
            {
                (bool flowControl, error) = await BindViewBegForManureGroup(model);
                if (!flowControl && error != null)
                {
                    TempData["ErrorOnManureGroup"] = error.Message;
                }
                return View(model);
            }
            if (model.ManureGroupIdForFilter == (int)NMP.Commons.Enums.ManureTypes.OtherLiquidMaterials || model.ManureGroupIdForFilter == (int)NMP.Commons.Enums.ManureTypes.OtherSolidMaterials)
            {
                (List<FarmManureTypeResponse> farmManureTypeList, error) = await _organicManureLogic.FetchFarmManureTypeByFarmId(model.FarmId ?? 0);
                if (error == null && farmManureTypeList.Count > 0)
                {
                    (List<CommonResponse> manureGroupList, error) = await _mannerLogic.FetchManureGroupList();
                    if (error == null)
                    {
                        model = await BindManureGroupDataForOtherManure(model, error, farmManureTypeList, manureGroupList);

                        return RedirectToAction(_tempDataLivestockImportExportDate, new { sessionId = model.SessionId });
                    }
                }
            }
            else
            {
                model.OtherMaterialName = null;
            }

            return await RedirectForManureGroup(model, error);
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in ManureGroup() post action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["ErrorOnManureGroup"] = ex.Message;
            return View(model);
        }
    }

    private async Task<IActionResult> RedirectForManureGroup(ReportViewModel model, Error? error)
    {
        (CommonResponse manureGroup, error) = await _mannerLogic.FetchManureGroupById(model.ManureGroupIdForFilter.Value);
        if (error == null)
        {
            model.ManureGroupName = manureGroup.Name;
        }
        else
        {
            TempData["ErrorOnManureGroup"] = error.Message;
            return View(model);
        }

        SetReportDataToSession(model);
        return RedirectToAction(_manureType, new { sessionId = model.SessionId });
    }

    private async Task<ReportViewModel> BindManureGroupDataForOtherManure(ReportViewModel model, Error? error, List<FarmManureTypeResponse> farmManureTypeList, List<CommonResponse> manureGroupList)
    {
        model.OtherMaterialName = farmManureTypeList.FirstOrDefault(x => x.ManureTypeID == model.ManureGroupIdForFilter)?.ManureTypeName;
        model.ManureGroupId = manureGroupList.FirstOrDefault(x => x.Name.Equals(Resource.lblOtherOrganicMaterials, StringComparison.OrdinalIgnoreCase))?.Id ?? 0;
        model.ManureTypeId = model.ManureGroupIdForFilter;
        model.ManureTypeName = farmManureTypeList.FirstOrDefault(x => x.ManureTypeID == model.ManureGroupIdForFilter)?.ManureTypeName;
        (ManureType? manureType, error) = await _mannerLogic.FetchManureTypeByManureTypeId(model.ManureGroupIdForFilter.Value);
        if ((error == null || string.IsNullOrWhiteSpace(error.Message)) && manureType != null)
        {
            model.IsManureTypeLiquid = manureType.IsLiquid;
        }
        ReportViewModel? reportViewModel = GetReportDataFromSession(model.SessionId);
        if (reportViewModel != null && reportViewModel.ManureTypeId != null && reportViewModel.ManureTypeId != model.ManureTypeId)
        {
            model.IsManureTypeChange = true;
        }
        SetReportDataToSession(model);
        return model;
    }

    [HttpGet]
    public IActionResult BackActionForManureType(Guid? sessionId)
    {
        _logger.LogTrace($"Report Controller : BackActionForManureType() action called");
        ReportViewModel? model = GetReportDataFromSession(sessionId);
        if (model == null)
        {
            return RedirectToAction(_farmListAction, "Farm", new { sessionId = sessionId }  );
        }

        if (model.IsCheckAnswer)
        {
            return RedirectToAction(_livestockImportExportCheckAnswerAction, new { sessionId = sessionId });
        }
        else if (model.IsImport != null)
        {
            return RedirectToAction(_manageImportExportAction, new
            {
                q = model.EncryptedFarmId,
                y = _farmDataProtector.Protect(model.Year.ToString()),
                sessionId = sessionId
            });
        }
        else
        {
            if (!model.IsManageImportExport)
            {
                if (model.ImportExport == (int)NMP.Commons.Enums.ImportExport.Import)
                {
                    return RedirectToAction(_isAnyLivestockImportAction, new { sessionId = sessionId });
                }
                else
                {
                    return RedirectToAction(_isAnyLivestockExportAction, new { sessionId = sessionId });
                }
            }
            else
            {
                return RedirectToAction(_importExportOptionAction, new { sessionId = sessionId });
            }
        }
    }

    [HttpGet]
    public IActionResult OtherMaterialName(Guid? sessionId)
    {
        _logger.LogTrace("Report Controller : OtherMaterialName() action called");
        ReportViewModel? model = GetReportDataFromSession(sessionId);
        if (model == null)
        {
            return RedirectToAction(_farmListAction, "Farm", new { sessionId = sessionId });
        }
        BindNMPTFarmIdAndNameForNavigation(model);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> OtherMaterialName(ReportViewModel model)
    {
        _logger.LogTrace("Report Controller : OtherMaterialName() post action called");
        try
        {
            if (model.OtherMaterialName == null)
            {
                ModelState.AddModelError("OtherMaterialName", Resource.MsgEnterNameOfTheMaterial);
            }

            (bool farmManureExist, Error error) = await _organicManureLogic.FetchFarmManureTypeCheckByFarmIdAndManureTypeId(model.FarmId.Value, model.ManureTypeId.Value, model.OtherMaterialName);
            if (string.IsNullOrWhiteSpace(error?.Message) && farmManureExist)
            {

                ModelState.AddModelError("OtherMaterialName", Resource.MsgThisManureTypeNameAreadyExist);

            }
            BindNMPTFarmIdAndNameForNavigation(model);
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            SetReportDataToSession(model);
            if (model.IsCheckAnswer && (!model.IsManureTypeChange))
            {
                return RedirectToAction(_livestockImportExportCheckAnswerAction, new { sessionId = model.SessionId });
            }
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in OtherMaterialName() post action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["OtherMaterialNameError"] = ex.Message;
            return View(model);
        }

        return RedirectToAction(_tempDataLivestockImportExportDate, new {sessionId=model.SessionId});
    }
    [HttpGet]
    public IActionResult DeleteLivestockImportExport(Guid? sessionId)
    {
        _logger.LogTrace("Report Controller : DeleteLivestockImportExport() action called");
        ReportViewModel? model = GetReportDataFromSession(sessionId);
        try
        {
            if (model == null)
            {
                return RedirectToAction(_farmListAction, "Farm", new { sessionId = sessionId });
            }
            BindNMPTFarmIdAndNameForNavigation(model);
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in DeleteLivestockImportExport() get action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["ErrorOnCheckYourAnswers"] = ex.Message;
            return RedirectToAction(_livestockImportExportCheckAnswerAction, new {sessionId});
        }
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteLivestockImportExport(ReportViewModel model)
    {
        _logger.LogTrace("Report Controller : DeleteLivestockImportExport() post action called");
        BindNMPTFarmIdAndNameForNavigation(model);
        try
        {
            if (model.IsDeleteLivestockImportExport == null)
            {
                ModelState.AddModelError("IsDeleteLivestockImportExport", Resource.MsgSelectAnOptionBeforeContinuing);
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }
            if (!model.IsDeleteLivestockImportExport.Value)
            {
                return RedirectToAction(_livestockImportExportCheckAnswerAction, new { sessionId = model.SessionId });
            }
            else
            {
                if (!string.IsNullOrWhiteSpace(model.EncryptedId))
                {
                    Error? error = null;
                    //pooja
                    int id = Convert.ToInt32(_reportDataProtector.Unprotect(model.EncryptedId));
                    (_, error) = await _reportLogic.DeleteNutrientsLoadingManureByIdAsync(id);
                    if (!string.IsNullOrWhiteSpace(error?.Message))
                    {
                        TempData["DeleteLivestockImportExportError"] = error.Message;
                        return View(model);
                    }

                    (bool flowControl, IActionResult value, List<NutrientsLoadingManures> nutrientsLoadingManureList, string successMsg) = await BindSuccessMsgForDeleteImportExport(model);
                    if (!flowControl)
                    {
                        return value;
                    }
                    return RedirectDeleteLivestockImportExportWithSuccessMsg(model, error, successMsg, nutrientsLoadingManureList);


                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in DeleteLivestockImportExport() post action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["DeleteLivestockImportExportError"] = ex.Message;
            return View(model);
        }

        return View(model);
    }

    private async Task<(bool flowControl, IActionResult value, List<NutrientsLoadingManures>, string)> BindSuccessMsgForDeleteImportExport(ReportViewModel model)
    {
        string successMsg = _reportDataProtector.Protect(string.Format(Resource.lblYouHaveRemovedImportExport,
            model.ImportExport == (int)NMP.Commons.Enums.ImportExport.Import ? Resource.lblImport.ToLower() :
        Resource.lblExport.ToLower()));
        (List<NutrientsLoadingManures> nutrientsLoadingManureList, Error? error) = await _reportLogic.FetchNutrientsLoadingManuresByFarmId(model.FarmId.Value, model.Year ?? 0);
        if (!string.IsNullOrWhiteSpace(error?.Message))
        {
            TempData["DeleteLivestockImportExportError"] = error.Message;
            return (flowControl: false, value: View(model), nutrientsLoadingManureList, successMsg);
        }

        return (flowControl: true, value: null, nutrientsLoadingManureList, successMsg);
    }

    private IActionResult RedirectDeleteLivestockImportExportWithSuccessMsg(ReportViewModel model, Error error, string successMsg, List<NutrientsLoadingManures> nutrientsLoadingManureList)
    {
        //pooja
        if (string.IsNullOrWhiteSpace(error?.Message) && nutrientsLoadingManureList.Count > 0)
        {
            if (nutrientsLoadingManureList.Any(x => x.Year.HasValue && x.Year.Value == model.Year))
            {
                return RedirectToAction(_manageImportExportAction, new
                {
                    q = model.EncryptedFarmId,
                    y = _farmDataProtector.Protect(model.Year.ToString()),
                    r = successMsg,
                    sessionId = model.SessionId
                });

            }
            else if (!model.IsCheckList)
            {
                return RedirectToAction("UpdateLivestockImportExport", new
                {
                    q = model.EncryptedFarmId,
                    r = successMsg,
                    sessionId = model.SessionId
                });
            }
            else
            {
                return RedirectToAction(_livestockManureNitrogenReportChecklist, new { r = successMsg });
            }
        }
        else if (model.IsCheckList)
        {
            model = ResetReportDataFromSession(false,model.SessionId);
            SetReportDataToSession(model);
            return RedirectToAction(_livestockManureNitrogenReportChecklist, new { r = successMsg });
        }
        else
        {
            successMsg = _farmDataProtector.Protect(string.Format(Resource.lblYouHaveRemovedImportExport,
        model.ImportExport == (int)NMP.Commons.Enums.ImportExport.Import ? Resource.lblImport.ToLower() :
    Resource.lblExport.ToLower()));
            return RedirectToAction(_farmSummaryAction, "Farm", new
            {
                id = model.EncryptedFarmId,
                q = _farmDataProtector.Protect(Resource.lblTrue),
                r = successMsg,
            });
        }
    }

    [HttpGet]
    public async Task<IActionResult> LivestockManureNFarmLimitReport(Guid? sessionId)
    {
        ReportViewModel? model = GetReportDataFromSession(sessionId);
        if (model == null)
        {
            return RedirectToAction(_farmListAction, "Farm", new { sessionId = sessionId });
        }

        BindNMPTFarmIdAndNameForNavigation(model);
        int totalLivestockManureCapacity = 0;
        (FarmResponse? farm, Error? error) = await _farmLogic.FetchFarmByIdAsync(model.FarmId.Value);
        if (!string.IsNullOrWhiteSpace(error?.Message))
        {
            TempData[_tempDataErrorOnLivestockManureNitrogenReport] = error.Message;
            return RedirectToAction(_livestockManureNitrogenReportChecklist, new { sessionId = sessionId });
        }
        model.Farm = new FarmResponse();
        model.Farm = farm;
        (NutrientsLoadingFarmDetail? nutrientsLoadingFarmDetail, error) = await _reportLogic.FetchNutrientsLoadingFarmDetailsByFarmIdAndYearAsync(model.Farm.ID??0, model.Year.Value);
        if (!string.IsNullOrWhiteSpace(error?.Message))
        {
            TempData[_tempDataErrorOnLivestockManureNitrogenReport] = error.Message;
            return RedirectToAction(_livestockManureNitrogenReportChecklist, new { sessionId = sessionId });
        }
        model.IsGrasslandDerogation = nutrientsLoadingFarmDetail.Derogation.Value;
        bool isScotland = IsScotland(model);
        ViewBag.IsScotland = isScotland;
        BindFarmLimitForLivestockReport(nutrientsLoadingFarmDetail);
        totalLivestockManureCapacity = BindTotalLivestockManureCapacityLivestockReport(totalLivestockManureCapacity, nutrientsLoadingFarmDetail, isScotland);

        ViewBag.TotalLivestockManureCapacity = totalLivestockManureCapacity;
        ViewBag.AreaInsideNVZ = nutrientsLoadingFarmDetail.LandInNVZ;
        ViewBag.AreaOutsideNVZ = nutrientsLoadingFarmDetail.LandNotNVZ;
        (List<NutrientsLoadingLiveStockViewModel> nutrientsLoadingLiveStockList, error) = await _reportLogic.FetchLivestockByFarmIdAndYear(model.Farm.ID??0 , model.Year.Value, IsScotland(model));
        if (!string.IsNullOrWhiteSpace(error?.Message))
        {
            TempData[_tempDataErrorOnLivestockManureNitrogenReport] = error.Message;
            return RedirectToAction(_livestockManureNitrogenReportChecklist, new { sessionId = sessionId });
        }
        ViewBag.LivestockManureTotalNCapacityForNVZ = nutrientsLoadingFarmDetail.LandInNVZ * 170;
        // Scotland: only land in NVZ counts towards the livestock manure total N capacity
        decimal landOutsideNVZCapacity = isScotland ? 0 : (nutrientsLoadingFarmDetail.LandNotNVZ ?? 0) * 250;
        ViewBag.LivestockManureTotalNCapacityForNotInNVZ = landOutsideNVZCapacity;
        ViewBag.LivestockManureTotalNCapacity = (int)Math.Round(((nutrientsLoadingFarmDetail.LandInNVZ ?? 0) * 170) + landOutsideNVZCapacity, 0);


        (List<NutrientsLoadingManures> nutrientsLoadingManureList, error) = await _reportLogic.FetchNutrientsLoadingManuresByFarmId(model.Farm.ID??0, model.Year ?? 0);
        if (!string.IsNullOrWhiteSpace(error?.Message))
        {
            TempData[_tempDataErrorOnLivestockManureNitrogenReport] = error.Message;
            return RedirectToAction(_livestockManureNitrogenReportChecklist, new { sessionId = sessionId });
        }

        (List<ManureType> selectedManureTypes, error) = await _mannerLogic.FetchManureTypeList((int)NMP.Commons.Enums.ManureGroup.LivestockManure, model.Farm.CountryID.Value);
        if (!string.IsNullOrWhiteSpace(error?.Message))
        {
            TempData[_tempDataErrorOnLivestockManureNitrogenReport] = error.Message;
            return RedirectToAction(_livestockManureNitrogenReportChecklist, new { sessionId = sessionId });
        }

        (decimal totalNImportedLivestock, decimal totalNExportedLivestock, decimal totalImportedGrazingLivestock,
        decimal totalImportedNonGrazingLivestock, decimal totalExportedGrazingLivestock, decimal totalExportedNonGrazingLivestock) = BindTotalPropertiesForLivestockManureReport(nutrientsLoadingManureList, selectedManureTypes);

        int homeProducedLivestockManures = nutrientsLoadingLiveStockList.Count > 0 ? (int)Math.Round(nutrientsLoadingLiveStockList.Sum(x => x.TotalNProduced.Value), 0) : 0;
        int totalNLoading = (int)Math.Round((homeProducedLivestockManures + totalNImportedLivestock) - (totalNExportedLivestock), 0);
        ViewBag.TotalNImportedLivestock = (int)Math.Round(totalNImportedLivestock, 0);
        ViewBag.HomeProducedLivestockManures = homeProducedLivestockManures;
        ViewBag.TotalNExportedLivestock = (int)Math.Round(totalNExportedLivestock, 0);
        int total = (int)Math.Round(totalNImportedLivestock - totalNExportedLivestock, 0);
        BindTotalImportExportTotalN(total);

        ViewBag.TotalNLoading = totalNLoading;
        ViewBag.AverageLivestockManureTotalNLoading = (int)Math.Round(totalNLoading / (nutrientsLoadingFarmDetail.LandInNVZ ?? 0 + (nutrientsLoadingFarmDetail.LandNotNVZ ?? 0)), 0);
        ViewBag.ComplianceOrNot = totalLivestockManureCapacity >= totalNLoading ? Resource.lblCompliance : Resource.lblNonCompliance;


        (List<LivestockTypeResponse> livestockList, error) = await _reportLogic.FetchLivestockTypes();
        if (!string.IsNullOrWhiteSpace(error?.Message))
        {
            TempData[_tempDataErrorOnLivestockManureNitrogenReport] = error.Message;
            return RedirectToAction(_livestockManureNitrogenReportChecklist, new { sessionId = sessionId });
        }
        //if farm is Non derogated then need to set VealCalf is grazing 
        if (nutrientsLoadingFarmDetail.Derogation != null && (!nutrientsLoadingFarmDetail.Derogation.Value))
        {
            livestockList.Where(c => c.ID == (int)NMP.Commons.Enums.Livestock.VealCalf).ToList().ForEach(c => c.IsGrazing = true);

        }
        List<int> grazingLivestockList = livestockList.Where(mt => mt.IsGrazing.HasValue && mt.IsGrazing.Value).Select(mt => mt.ID).ToList();
        List<int> nonGrazingLivestockList = livestockList.Where(mt => mt.IsGrazing.HasValue && !mt.IsGrazing.Value).Select(mt => mt.ID).ToList();
        if (nutrientsLoadingLiveStockList.Count > 0)
        {
            BindGrazedAndNonGrazedListLivestockReport(nutrientsLoadingLiveStockList, grazingLivestockList, nonGrazingLivestockList, livestockList);
        }



        // for derogation
        CalculateAreaRequiredForGrazingAnNonGrazingLivestockReport(nutrientsLoadingFarmDetail, nutrientsLoadingLiveStockList, totalImportedGrazingLivestock, totalImportedNonGrazingLivestock, totalExportedGrazingLivestock, totalExportedNonGrazingLivestock, livestockList);
        _logger.LogTrace("Report Controller : CropAndFieldManagement() post action called");
        return View(model);
    }

    private
        (decimal, decimal, decimal, decimal, decimal, decimal) BindTotalPropertiesForLivestockManureReport(List<NutrientsLoadingManures> nutrientsLoadingManureList, List<ManureType> selectedManureTypes)
    {
        decimal totalNImportedLivestock = 0;
        decimal totalNExportedLivestock = 0;
        decimal totalImportedGrazingLivestock = 0;
        decimal totalImportedNonGrazingLivestock = 0;
        decimal totalExportedGrazingLivestock = 0;
        decimal totalExportedNonGrazingLivestock = 0;
        if (nutrientsLoadingManureList.Count > 0 && selectedManureTypes.Count > 0)
        {
            var selectedManureTypeIds = selectedManureTypes.Select(mt => mt.Id).ToList();

            totalNImportedLivestock = nutrientsLoadingManureList
            .Where(x => selectedManureTypeIds.Contains(x.ManureTypeID)
            && x.NTotal.HasValue && x.ManureLookupType == Resource.lblImport)
            .Sum(x => x.NTotal.Value);

            ViewBag.TotalPImportedLivestock = (int)Math.Round(
          nutrientsLoadingManureList
          .Where(x => selectedManureTypeIds.Contains(x.ManureTypeID)
          && x.PTotal.HasValue && x.ManureLookupType == Resource.lblImport)
          .Sum(x => x.PTotal.Value), 0);

            totalImportedGrazingLivestock = nutrientsLoadingManureList
           .Where(x => !Enum.GetValues(typeof(NonGrazingManureType))
           .Cast<NonGrazingManureType>()
           .Select(e => (int)e)
           .Contains(x.ManureTypeID)
           && x.NTotal.HasValue && x.ManureLookupType == Resource.lblImport
           && selectedManureTypeIds.Contains(x.ManureTypeID))
           .Sum(x => x.NTotal.Value);

            ViewBag.TotalNImportedGrazingLivestock = totalImportedGrazingLivestock;

            totalImportedNonGrazingLivestock = BindTotalImportedNonGrazingLivestock(nutrientsLoadingManureList, selectedManureTypeIds);
            ViewBag.TotalPImportedGrazingLivestock = (int)Math.Round(
            nutrientsLoadingManureList
           .Where(x => !Enum.GetValues(typeof(NonGrazingManureType))
           .Cast<NonGrazingManureType>()
           .Select(e => (int)e)
           .Contains(x.ManureTypeID)
           && x.PTotal.HasValue && x.ManureLookupType == Resource.lblImport
           && selectedManureTypeIds.Contains(x.ManureTypeID))
           .Sum(x => x.PTotal.Value), 0);

            ViewBag.TotalPImportedNonGrazingLivestock = (int)Math.Round(
            nutrientsLoadingManureList
            .Where(x => Enum.GetValues(typeof(NonGrazingManureType))
            .Cast<NonGrazingManureType>()
            .Select(e => (int)e)
            .Contains(x.ManureTypeID)
            && x.PTotal.HasValue
            && x.ManureLookupType == Resource.lblImport
            && selectedManureTypeIds.Contains(x.ManureTypeID))
            .Sum(x => x.PTotal.Value),
            0);

            ViewBag.TotalQuantityImportedLivestock = nutrientsLoadingManureList
            .Where(x => selectedManureTypeIds.Contains(x.ManureTypeID)
            && x.Quantity.HasValue && x.ManureLookupType == Resource.lblImport)
            .Sum(x => x.Quantity.Value);

            BindAllImportData(nutrientsLoadingManureList, selectedManureTypes, selectedManureTypeIds);

            totalNExportedLivestock = nutrientsLoadingManureList
            .Where(x => selectedManureTypeIds.Contains(x.ManureTypeID)
            && x.NTotal.HasValue && x.ManureLookupType == Resource.lblExport)
            .Sum(x => x.NTotal.Value);


            ViewBag.TotalPExportedLivestock = (int)Math.Round(
           nutrientsLoadingManureList
           .Where(x => selectedManureTypeIds.Contains(x.ManureTypeID)
           && x.PTotal.HasValue && x.ManureLookupType == Resource.lblExport)
           .Sum(x => x.PTotal.Value), 0);

            ViewBag.TotalQuantityExportedLivestock = nutrientsLoadingManureList
           .Where(x => selectedManureTypeIds.Contains(x.ManureTypeID)
           && x.Quantity.HasValue && x.ManureLookupType == Resource.lblExport)
           .Sum(x => x.Quantity.Value);

            totalExportedGrazingLivestock = BindTotalNExportedGrazingLivestock(nutrientsLoadingManureList, selectedManureTypeIds);

            ViewBag.TotalPExportedGrazingLivestock = (int)Math.Round(
            nutrientsLoadingManureList
            .Where(x => !Enum.GetValues(typeof(NonGrazingManureType))
            .Cast<NonGrazingManureType>()
            .Select(e => (int)e)
            .Contains(x.ManureTypeID)
            && x.PTotal.HasValue
            && x.ManureLookupType == Resource.lblExport
            && selectedManureTypeIds.Contains(x.ManureTypeID))
            .Sum(x => x.PTotal.Value), 0);

            totalExportedNonGrazingLivestock = BindTotalExportedNonGrazingLivestock(nutrientsLoadingManureList, selectedManureTypeIds);

            ViewBag.TotalPExportedNonGrazingLivestock = (int)Math.Round(
            nutrientsLoadingManureList
            .Where(x => Enum.GetValues(typeof(NonGrazingManureType))
            .Cast<NonGrazingManureType>()
            .Select(e => (int)e)
            .Contains(x.ManureTypeID)
            && x.PTotal.HasValue
            && x.ManureLookupType == Resource.lblExport
            && selectedManureTypeIds.Contains(x.ManureTypeID))
            .Sum(x => x.PTotal.Value), 0);

            BindExportOfLivestockManureList(nutrientsLoadingManureList, selectedManureTypes, selectedManureTypeIds);
        }
        return (totalNImportedLivestock, totalNExportedLivestock, totalImportedGrazingLivestock,
            totalImportedNonGrazingLivestock, totalExportedGrazingLivestock, totalExportedNonGrazingLivestock);
    }

    private decimal BindTotalImportedNonGrazingLivestock(List<NutrientsLoadingManures> nutrientsLoadingManureList, List<int?> selectedManureTypeIds)
    {
        decimal totalImportedNonGrazingLivestock = nutrientsLoadingManureList
        .Where(x => Enum.GetValues(typeof(NonGrazingManureType))
        .Cast<NonGrazingManureType>()
        .Select(e => (int)e)
        .Contains(x.ManureTypeID)
        && x.NTotal.HasValue
        && x.ManureLookupType == Resource.lblImport
        && selectedManureTypeIds.Contains(x.ManureTypeID))
        .Sum(x => x.NTotal.Value);
        ViewBag.TotalNImportedNonGrazingLivestock = totalImportedNonGrazingLivestock;
        return totalImportedNonGrazingLivestock;
    }

    private void BindAllImportData(List<NutrientsLoadingManures> nutrientsLoadingManureList, List<ManureType> selectedManureTypes, List<int?> selectedManureTypeIds)
    {
        var allImportData = nutrientsLoadingManureList
        .Where(x => selectedManureTypeIds.Contains(x.ManureTypeID)
        && x.ManureLookupType?.ToUpper() == Resource.lblImport.ToUpper())
        .Select(x => new
        {
            Manure = x,
            Unit = (selectedManureTypes.FirstOrDefault(mt => mt.Id.HasValue && mt.Id.Value == x.ManureTypeID)?.IsLiquid ?? false)
            ? Resource.lblCubicMeters
            : Resource.lbltonnes
        })
        .ToList();

        if (allImportData.Count > 0)
        {
            ViewBag.ImportOfLivestockManureList = allImportData;
        }
    }

    private decimal BindTotalExportedNonGrazingLivestock(List<NutrientsLoadingManures> nutrientsLoadingManureList, List<int?> selectedManureTypeIds)
    {
        decimal totalExportedNonGrazingLivestock = nutrientsLoadingManureList
        .Where(x => Enum.GetValues(typeof(NonGrazingManureType))
        .Cast<NonGrazingManureType>()
        .Select(e => (int)e)
        .Contains(x.ManureTypeID)
        && x.NTotal.HasValue
        && x.ManureLookupType == Resource.lblExport
        && selectedManureTypeIds.Contains(x.ManureTypeID))
        .Sum(x => x.NTotal.Value);
        ViewBag.TotalNExportedNonGrazingLivestock = totalExportedNonGrazingLivestock;
        return totalExportedNonGrazingLivestock;
    }

    private decimal BindTotalNExportedGrazingLivestock(List<NutrientsLoadingManures> nutrientsLoadingManureList, List<int?> selectedManureTypeIds)
    {
        decimal totalExportedGrazingLivestock = nutrientsLoadingManureList
        .Where(x => !Enum.GetValues(typeof(NonGrazingManureType))
        .Cast<NonGrazingManureType>()
        .Select(e => (int)e)
        .Contains(x.ManureTypeID)
        && x.NTotal.HasValue && x.ManureLookupType == Resource.lblExport
        && selectedManureTypeIds.Contains(x.ManureTypeID))
        .Sum(x => x.NTotal.Value);
        ViewBag.TotalNExportedGrazingLivestock = totalExportedGrazingLivestock;
        return totalExportedGrazingLivestock;
    }

    private void BindExportOfLivestockManureList(List<NutrientsLoadingManures> nutrientsLoadingManureList, List<ManureType> selectedManureTypes, List<int?> selectedManureTypeIds)
    {
        var allExportData = nutrientsLoadingManureList
        .Where(x => selectedManureTypeIds.Contains(x.ManureTypeID)
        && x.ManureLookupType?.ToUpper() == Resource.lblExport.ToUpper())
        .Select(x => new
        {
            Manure = x,
            Unit = (selectedManureTypes.FirstOrDefault(mt => mt.Id.HasValue && mt.Id.Value == x.ManureTypeID)?.IsLiquid ?? false)
            ? Resource.lblCubicMeters
            : Resource.lbltonnes
        })
        .ToList();
        if (allExportData.Count > 0)
        {
            ViewBag.ExportOfLivestockManureList = allExportData;
        }
    }

    private void BindGrazedAndNonGrazedListLivestockReport(List<NutrientsLoadingLiveStockViewModel> nutrientsLoadingLiveStockList, List<int> grazingLivestockList, List<int> nonGrazingLivestockList, List<LivestockTypeResponse> livestockList)
    {
        if (nutrientsLoadingLiveStockList.Any(x => nonGrazingLivestockList.Contains(x.LiveStockTypeID.Value)))
        {
            foreach (var nonGrazing in nutrientsLoadingLiveStockList.Where(x => nonGrazingLivestockList.Contains(x.LiveStockTypeID.Value)))
            {
                decimal? defaultOccupancy = livestockList.Where(x => x.ID == nonGrazing.LiveStockTypeID).Select(x => x.Occupancy).FirstOrDefault();
                if (defaultOccupancy != null)
                {
                    decimal defaultNitrogen = livestockList.Where(x => x.ID == nonGrazing.LiveStockTypeID).Select(x => x.NByUnit.Value).FirstOrDefault();
                    nonGrazing.NitrogenStandard = defaultNitrogen * ((nonGrazing.Occupancy ?? 0) / defaultOccupancy);
                }
            }
        }
        if (nutrientsLoadingLiveStockList.Any(x => grazingLivestockList.Contains(x.LiveStockTypeID.Value)))
        {
            ViewBag.NutrientsLoadingLiveStockGrazingList = nutrientsLoadingLiveStockList.Where(x => grazingLivestockList.Contains(x.LiveStockTypeID.Value)).ToList();
            ViewBag.NutrientsLoadingLiveStockGrazingTotalN = nutrientsLoadingLiveStockList.Where(x => grazingLivestockList.Contains(x.LiveStockTypeID.Value)).Sum(x => x.TotalNProduced);
            ViewBag.NutrientsLoadingLiveStockGrazingTotalP = nutrientsLoadingLiveStockList.Where(x => grazingLivestockList.Contains(x.LiveStockTypeID.Value)).Sum(x => x.TotalPProduced);
        }
        if (nutrientsLoadingLiveStockList.Any(x => nonGrazingLivestockList.Contains(x.LiveStockTypeID.Value)))
        {
            ViewBag.NutrientsLoadingLiveStockNonGrazingList = nutrientsLoadingLiveStockList.Where(x => nonGrazingLivestockList.Contains(x.LiveStockTypeID.Value)).ToList();
            ViewBag.NutrientsLoadingLiveStockNonGrazingTotalN = nutrientsLoadingLiveStockList.Where(x => nonGrazingLivestockList.Contains(x.LiveStockTypeID.Value)).Sum(x => x.TotalNProduced);
            ViewBag.NutrientsLoadingLiveStockNonGrazingTotalP = nutrientsLoadingLiveStockList.Where(x => nonGrazingLivestockList.Contains(x.LiveStockTypeID.Value)).Sum(x => x.TotalPProduced);
        }
    }

    private void CalculateAreaRequiredForGrazingAnNonGrazingLivestockReport(NutrientsLoadingFarmDetail nutrientsLoadingFarmDetail, List<NutrientsLoadingLiveStockViewModel> nutrientsLoadingLiveStockList, decimal totalImportedGrazingLivestock, decimal totalImportedNonGrazingLivestock, decimal totalExportedGrazingLivestock, decimal totalExportedNonGrazingLivestock, List<LivestockTypeResponse> livestockList)
    {
        List<int> grazingLivestockList = livestockList.Where(mt => mt.IsGrazing.HasValue && mt.IsGrazing.Value).Select(mt => mt.ID).ToList();
        List<int> nonGrazingLivestockList = livestockList.Where(mt => mt.IsGrazing.HasValue && !mt.IsGrazing.Value).Select(mt => mt.ID).ToList();
        if (nutrientsLoadingFarmDetail != null && nutrientsLoadingFarmDetail.Derogation.HasValue && nutrientsLoadingFarmDetail.Derogation.Value && (grazingLivestockList.Count > 0 || nonGrazingLivestockList.Count > 0))
        {
            decimal areaReqForGrazingLivestock = nutrientsLoadingLiveStockList
             .Where(x => grazingLivestockList.Contains(x.LiveStockTypeID.Value)
             && x.TotalNProduced.HasValue)
             .Sum(x => x.TotalNProduced.Value);
            areaReqForGrazingLivestock += totalImportedGrazingLivestock;
            areaReqForGrazingLivestock -= totalExportedGrazingLivestock;

            decimal areaReqForNonGrazingLivestock = nutrientsLoadingLiveStockList
             .Where(x => nonGrazingLivestockList.Contains(x.LiveStockTypeID.Value)
             && x.TotalNProduced.HasValue)
             .Sum(x => x.TotalNProduced.Value);

            areaReqForNonGrazingLivestock += totalImportedNonGrazingLivestock;
            areaReqForNonGrazingLivestock -= totalExportedNonGrazingLivestock;
            ViewBag.AreaReqForGrazingLivestock = Math.Round(areaReqForGrazingLivestock / 250, 2);
            ViewBag.AreaReqForNonGrazingLivestock = Math.Round(areaReqForNonGrazingLivestock / 170, 2);
            ViewBag.TotalAreaReqForLivestock = (ViewBag.AreaReqForNonGrazingLivestock != null &&
            ViewBag.AreaReqForGrazingLivestock != null) ? Math.Round(ViewBag.AreaReqForGrazingLivestock + ViewBag.AreaReqForNonGrazingLivestock, 2) : 0;
            CalculateAreaRequiredForLivestockReport(nutrientsLoadingFarmDetail, areaReqForNonGrazingLivestock);
        }
    }

    private void CalculateAreaRequiredForLivestockReport(NutrientsLoadingFarmDetail? nutrientsLoadingFarmDetail, decimal areaReqForNonGrazingLivestock)
    {
        if (nutrientsLoadingFarmDetail.LandNotNVZ != null && nutrientsLoadingFarmDetail.LandNotNVZ > 0)
        {
            decimal capacityOfLandOutside = (nutrientsLoadingFarmDetail.LandNotNVZ ?? 0) * 250;
            if (capacityOfLandOutside > areaReqForNonGrazingLivestock)
            {
                ViewBag.AreaReqForNonGrazingLivestock = Math.Round(areaReqForNonGrazingLivestock / 250, 2);
            }
            else
            {
                ViewBag.AreaReqForNonGrazingLivestock = Math.Round(nutrientsLoadingFarmDetail.LandNotNVZ.Value + (areaReqForNonGrazingLivestock - capacityOfLandOutside) / 170, 2);
            }

            ViewBag.TotalAreaReqForLivestock = (ViewBag.AreaReqForNonGrazingLivestock != null &&
            ViewBag.AreaReqForGrazingLivestock != null) ? Math.Round(ViewBag.AreaReqForGrazingLivestock + ViewBag.AreaReqForNonGrazingLivestock, 2) : 0;
        }
    }
    private void BindFarmLimitForLivestockReport(NutrientsLoadingFarmDetail? nutrientsLoadingFarmDetail)
    {
        if (nutrientsLoadingFarmDetail.Derogation.Value)
        {
            ViewBag.FarmLimitForGrazing = 250;
            ViewBag.FarmLimitForNonGrazing = 170;
        }
        else
        {
            ViewBag.FarmLimit = 170;
            ViewBag.FarmLimitForLandOutsideNVZ = 250;
        }
    }

    private int BindTotalLivestockManureCapacityLivestockReport(int totalLivestockManureCapacity, NutrientsLoadingFarmDetail? nutrientsLoadingFarmDetail, bool isScotland)
    {
        if (!isScotland && nutrientsLoadingFarmDetail.LandInNVZ != null && nutrientsLoadingFarmDetail.LandNotNVZ != null
            && nutrientsLoadingFarmDetail.LandInNVZ > 0 && nutrientsLoadingFarmDetail.LandNotNVZ > 0)
        {
            ViewBag.IsAllInNVZ = true;
            totalLivestockManureCapacity = (int)Math.Round((nutrientsLoadingFarmDetail.LandInNVZ.Value * 170) + (nutrientsLoadingFarmDetail.LandNotNVZ.Value * 250), 0);
        }
        else if (nutrientsLoadingFarmDetail.LandInNVZ != null && nutrientsLoadingFarmDetail.LandInNVZ > 0)
        {
            // Scotland only uses the 170 limit for land in NVZ, so the "outside NVZ" 250 limit text is not shown
            if (!isScotland)
            {
                ViewBag.IsAllNotInNVZ = true;
            }
            totalLivestockManureCapacity = (int)Math.Round(nutrientsLoadingFarmDetail.LandInNVZ.Value * 170, 0);
        }

        return totalLivestockManureCapacity;
    }


    private void BindTotalImportExportTotalN(int total)
    {
        string totalImportExportTotalN;
        if (total > 0)
        {
            totalImportExportTotalN = $"+{total}";
        }
        else if (total == 0)
        {
            totalImportExportTotalN = "0";
        }
        else
        {
            totalImportExportTotalN = string.Format("{0:N0}", total);
        }

        ViewBag.TotalImportExportTotalN = totalImportExportTotalN;
    }

    private static List<int> GetReportYearsList(int previousYears = 4)
    {
        int currentYear = DateTime.Now.Year;
        List<int> years = new List<int>();

        // Next year
        years.Add(currentYear + 1);

        // Current year
        years.Add(currentYear);

        // Previous years
        for (int i = 1; i <= previousYears; i++)
        {
            years.Add(currentYear - i);
        }

        return years;
    }

    private static Dictionary<string, int[]> GetNmaxReportCropGroups()
    {
        return new Dictionary<string, int[]>
        {
            { Resource.lblWinterWheat, new [] { (int)Enums.CropTypes.WinterWheat, (int)Enums.CropTypes.WholecropWinterWheat } },
            { Resource.lblSpringWheat, new [] { (int)Enums.CropTypes.SpringWheat, (int)Enums.CropTypes.WholecropSpringWheat } },
            { Resource.lblWinterBarley, new [] { (int)Enums.CropTypes.WinterBarley, (int)Enums.CropTypes.WholecropWinterBarley } },
            { Resource.lblSpringBarley, new [] { (int)Enums.CropTypes.SpringBarley, (int)Enums.CropTypes.WholecropSpringBarley } },
            { Resource.lblPotatoes, new [] { (int)Enums.CropTypes.PotatoVarietyGroup1, (int)Enums.CropTypes.PotatoVarietyGroup2, (int)Enums.CropTypes.PotatoVarietyGroup3, (int)Enums.CropTypes.PotatoVarietyGroup4 } },
            { Resource.lblFieldBeans, new [] { (int)Enums.CropTypes.WinterBeans, (int)Enums.CropTypes.SpringBeans } },
            { Resource.lblPeas, new [] { (int)Enums.CropTypes.Peas, (int)Enums.CropTypes.MarketPickPeas } },
            { Resource.lblGroup1Vegetables, new [] { (int)Enums.CropTypes.Asparagus, (int)Enums.CropTypes.Carrots, (int)Enums.CropTypes.Radish, (int)Enums.CropTypes.Swedes } },
            { Resource.lblGroup2Vegetables, new [] { (int)Enums.CropTypes.CelerySelfBlanching, (int)Enums.CropTypes.Courgettes, (int)Enums.CropTypes.DwarfBeans, (int)Enums.CropTypes.Lettuce, (int)Enums.CropTypes.BulbOnions, (int)Enums.CropTypes.SaladOnions, (int)Enums.CropTypes.Parsnips, (int)Enums.CropTypes.RunnerBeans, (int)Enums.CropTypes.Sweetcorn, (int)Enums.CropTypes.Turnips, (int)Enums.CropTypes.BabyLeafLettuce } },
            { Resource.lblGroup3Vegetables, new [] { (int)Enums.CropTypes.Beetroot, (int)Enums.CropTypes.BrusselSprouts, (int)Enums.CropTypes.Cabbage, (int)Enums.CropTypes.Calabrese, (int)Enums.CropTypes.Cauliflower, (int)Enums.CropTypes.Leeks } }
        };
    }

    private static Dictionary<string, int[]> GetNmaxReportCropGroupsForScotland()
    {
        return new Dictionary<string, int[]>
       {
            { Resource.lblWinterWheat, new [] { (int)Enums.CropTypes.WinterWheat, (int)Enums.CropTypes.WholecropWinterWheat } },
            { Resource.lblSpringWheat, new [] { (int)Enums.CropTypes.SpringWheat, (int)Enums.CropTypes.WholecropSpringWheat ,(int)Enums.CropTypes.WheatSpringUndersown } },

            { Resource.lblWinterBarley, new [] { (int)Enums.CropTypes.WinterBarley, (int)Enums.CropTypes.WholecropWinterBarley } },
            { Resource.lblSpringBarley, new [] { (int)Enums.CropTypes.SpringBarley, (int)Enums.CropTypes.WholecropSpringBarley, (int)Enums.CropTypes.BarleySpringUndersown } },

            { Resource.lblWinterOats, new [] { (int)Enums.CropTypes.WinterOats, (int)Enums.CropTypes.WholecropWinterOats } },
            { Resource.lblSpringOats, new [] { (int)Enums.CropTypes.SpringOats, (int)Enums.CropTypes.WholecropSpringOats, (int)Enums.CropTypes.OatsSpringUndersown } },

            { Resource.lblPotatoes, new [] { (int)Enums.CropTypes.PotatoVarietyGroup1, (int)Enums.CropTypes.PotatoVarietyGroup2, (int)Enums.CropTypes.PotatoVarietyGroup3, (int)Enums.CropTypes.PotatoVarietyGroup4 } },


            { Resource.lblWinterOilseedRapeAutumn, new [] { -(int)Enums.CropTypes.WinterOilseedRape} },
            { Resource.lblWinterOilseedRapeSpring, new [] { (int)Enums.CropTypes.WinterOilseedRape } },

            { Resource.lblSpringRye, new [] { (int)Enums.CropTypes.SpringRye, (int)Enums.CropTypes.ForageSpringRye, (int)Enums.CropTypes.SpringRyeUndersown } },
            { Resource.lblSpringTriticale, new [] { (int)Enums.CropTypes.SpringTriticale, (int)Enums.CropTypes.ForageSpringTriticale, (int)Enums.CropTypes.TriticaleSpringUndersown } }


        };
    }
    private static int? GetFirstCropTypeIdForYieldAdjustment(int cropTypeId)
    {
        var cropGroups = GetNmaxReportCropGroupsForScotland();
        RemoveCropTypeWithNoYieldAdjustment(cropGroups);
        var group = cropGroups
    .FirstOrDefault(g => g.Value.Contains(cropTypeId));

        return group.Value?.FirstOrDefault();
    }

    private static Dictionary<string, int[]> GetNmaxReportLettuceGroups()
    {
        return new Dictionary<string, int[]>
        {
            { Resource.lblLettuce, new [] { (int)Enums.CropTypes.Lettuce, (int)Enums.CropTypes.BabyLeafLettuce } },
        };
    }

    private static string GetGroupName(int cropId, int countryId)
    {
        var cropGroups = (countryId == (int)NMP.Commons.Enums.FarmCountry.Scotland) ? GetNmaxReportCropGroupsForScotland() : GetNmaxReportCropGroups();

        return cropGroups
    .FirstOrDefault(group => group.Value.Contains(cropId))
    .Key;
    }

    [HttpGet]
    public IActionResult DeleteNLLivestock(Guid? sessionId)
    {
        _logger.LogTrace("Report Controller : DeleteNLLivestock() action called");
        ReportViewModel? model = GetReportDataFromSession(sessionId);
        if (model == null)
        {
            return RedirectToAction(_farmListAction, "Farm", new {sessionId});
        }
        BindNMPTFarmIdAndNameForNavigation(model);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteNLLivestock(ReportViewModel model)
    {
        _logger.LogTrace("Report Controller : DeleteNLLivestock() post action called");
        try
        {
            if (model.IsDeleteNLLivestock == null)
            {
                ModelState.AddModelError("IsDeleteNLLivestock", Resource.MsgSelectAnOptionBeforeContinuing);
            }
            BindNMPTFarmIdAndNameForNavigation(model);

            if (!ModelState.IsValid)
            {
                return View(model);
            }
            if (!model.IsDeleteNLLivestock.Value)
            {
                return RedirectToAction(_livestockCheckAnswerAction, new {sessionId=model.SessionId});
            }
            else
            {
                if (!string.IsNullOrWhiteSpace(model.EncryptedNLLivestockID))
                {
                    return await RedirectForDeleteNLLivestock(model);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in DeleteNLLivestock() post action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["DeleteNLLivestockError"] = ex.Message;
            return View(model);
        }

        return View(model);
    }

    private async Task<IActionResult> RedirectForDeleteNLLivestock(ReportViewModel model)
    {
        Error? error = null;
        int id = Convert.ToInt32(_reportDataProtector.Unprotect(model.EncryptedNLLivestockID));
        (_, error) = await _reportLogic.DeleteNutrientsLoadingLivestockByIdAsync(id);
        if (!string.IsNullOrWhiteSpace(error?.Message))
        {
            TempData["DeleteNLLivestockError"] = error.Message;
            return View(model);
        }
        else
        {
            (List<NutrientsLoadingLiveStockViewModel> nutrientsLoadingLiveStockList, error) = await _reportLogic.FetchLivestockByFarmIdAndYear(model.FarmId.Value, model.Year.Value, IsScotland(model));
            if (string.IsNullOrWhiteSpace(error?.Message))
            {
                //pooja
                return SuccessRedirectForDeleteNLLivestock(model, nutrientsLoadingLiveStockList);
            }
            else
            {
                TempData["DeleteNLLivestockError"] = error.Message;
                return View(model);
            }
        }
    }

    private IActionResult SuccessRedirectForDeleteNLLivestock(ReportViewModel model, List<NutrientsLoadingLiveStockViewModel> nutrientsLoadingLiveStockList)
    {
        //pooja
        string successMsg = _reportDataProtector.Protect(string.Format(Resource.lblYouHaveRemovedJourneyName, model.LivestockGroupName));
        bool Issuccess = true;
        if (nutrientsLoadingLiveStockList.Count > 0)
        {

            return RedirectToAction(_manageLivestockAction, _report, new
            {
                q = model.EncryptedFarmId,
                y = model.EncryptedHarvestYear,
                r = successMsg,
                t = _reportDataProtector.Protect(Issuccess.ToString())
            });
        }
        else
        {
            model = ResetReportDataFromSession(true,model.SessionId);
            SetReportDataToSession(model);
            return RedirectToAction(_livestockManureNitrogenReportChecklist, _report, new
            {
                q = _reportDataProtector.Protect(Issuccess.ToString()),
                r = successMsg
            });
        }
    }

    private ReportViewModel? ResetReportDataFromSession(bool isLivestock,Guid? sessionId)
    {
        ReportViewModel? model = GetReportDataFromSession(sessionId);

        if (model == null)
        {
            return model;
        }

        if (isLivestock)
        {
            model.EncryptedNLLivestockID = null;
            ResetLivestockProperties(model);
            model.LivestockGroupName = null;
            model.LivestockTypeName = null;
        }
        else
        {
            ResetImportExportProperties(model);
            ResetNutrients(model);
        }

        return model;
    }

    private async Task<(NutrientsLoadingFarmDetail?, Error)> SaveGrasslandDerogationAsync(ReportViewModel model)
    {
        NutrientsLoadingFarmDetail? savedNutrientsLoadingFarmDetailsData = null;
        var (NutrientsLoadingFarmDetailsData, error) = await BindNutrientsLoadingFarmDetailData(model);
        if (NutrientsLoadingFarmDetailsData != null && string.IsNullOrWhiteSpace(error?.Message))
        {
            (savedNutrientsLoadingFarmDetailsData, error) =
           await _reportLogic.AddNutrientsLoadingFarmDetailsAsync(NutrientsLoadingFarmDetailsData);

        }

        if (!string.IsNullOrWhiteSpace(error?.Message))
        {
            return (null, error);
        }

        return (savedNutrientsLoadingFarmDetailsData, new Error());
    }

    private async Task<(NutrientsLoadingFarmDetail?, Error?)> BindNutrientsLoadingFarmDetailData(ReportViewModel model)
    {
        // Fetch livestock
        Error? error = null;
        (List<NutrientsLoadingLiveStockViewModel>? nutrientsLoadingLiveStockList, error) = await _reportLogic.FetchLivestockByFarmIdAndYear(model.FarmId.Value, model.Year ?? 0, IsScotland(model));
        if (!string.IsNullOrWhiteSpace(error?.Message))
        {
            return (null, error);
        }
        ViewBag.NutrientLivestockData = nutrientsLoadingLiveStockList;

        // Fetch manures
        (List<NutrientsLoadingManures> nutrientsLoadingManures, error) = await _reportLogic.FetchNutrientsLoadingManuresByFarmId(model.FarmId.Value, model.Year ?? 0);

        if (!string.IsNullOrWhiteSpace(error?.Message))
        {
            return (null, error);
        }

        ViewBag.NutrientsLoadingManuresData = nutrientsLoadingManures;
        (NutrientsLoadingFarmDetail? nutrientsLoadingFarmDetail, _) = await _reportLogic.FetchNutrientsLoadingFarmDetailsByFarmIdAndYearAsync(model.FarmId.Value, model.Year.Value);

        var NutrientsLoadingFarmDetailsData = new NutrientsLoadingFarmDetail
        {
            FarmID = model.FarmId,
            CalendarYear = model.Year,
            LandInNVZ = model.TotalAreaInNVZ,
            LandNotNVZ = model.TotalFarmArea - model.TotalAreaInNVZ,
            TotalFarmed = model.TotalFarmArea,
            Derogation = model.IsGrasslandDerogation,
            GrassPercentage = model.IsGrasslandDerogation == true
                ? model.GrassPercentage
                : null,
            ContingencyPlan = false,
            IsAnyLivestockImport = (model.IsAnyLivestockImport.HasValue || (nutrientsLoadingFarmDetail != null && nutrientsLoadingFarmDetail.IsAnyLivestockImport.HasValue))
                ? nutrientsLoadingManures?.Any(c => c.ManureLookupType == Resource.lblImport) == true
                : null,
            IsAnyLivestockExport = (model.IsAnyLivestockExport.HasValue || (nutrientsLoadingFarmDetail != null && nutrientsLoadingFarmDetail.IsAnyLivestockExport.HasValue))
                ? nutrientsLoadingManures?.Any(c => c.ManureLookupType == Resource.lblExport) == true
                : null,
            IsAnyLivestockNumber = model.IsAnyLivestockNumber.HasValue
                ? nutrientsLoadingLiveStockList?.Any() == true
                : null
        };
        return (NutrientsLoadingFarmDetailsData, error);

    }
    private void SetVegetableHints(Dictionary<string, int[]> cropGroups, Dictionary<int, string> cropTypeMap)
    {
        ViewBag.Group1VegetablesHint = BuildHint(cropGroups, Resource.lblGroup1Vegetables, cropTypeMap);
        ViewBag.Group2VegetablesHint = BuildHint(cropGroups, Resource.lblGroup2Vegetables, cropTypeMap);
        ViewBag.Group3VegetablesHint = BuildHint(cropGroups, Resource.lblGroup3Vegetables, cropTypeMap);
    }
    private static string BuildHint(Dictionary<string, int[]> groups, string key, Dictionary<int, string> map)
    {
        if (!groups.ContainsKey(key))
            return string.Empty;

        var list = groups[key].Where(map.ContainsKey).Select(id => map[id]).OrderBy(x => x).ToList();

        for (int i = 1; i < list.Count; i++)
            list[i] = list[i].ToLower();

        return string.Join(", ", list);
    }

    private static void RemoveVegetableGroups(Dictionary<string, int[]> cropGroups)
    {
        cropGroups.Remove(Resource.lblGroup1Vegetables);
        cropGroups.Remove(Resource.lblGroup2Vegetables);
        cropGroups.Remove(Resource.lblGroup3Vegetables);
    }

    private void SetLettuceHint(Dictionary<string, int[]> cropGroups, Dictionary<int, string> cropTypeMap)
    {
        ViewBag.LettuceFieldsListHint = BuildHint(cropGroups, Resource.lblLettuce, cropTypeMap);
    }

    private static int FetchNmaxLimit(int countryId, CropTypeLinkingResponse cropTypeLinkingResponse)
    {

        switch ((NMP.Commons.Enums.FarmCountry)countryId)
        {
            case NMP.Commons.Enums.FarmCountry.England:
                return cropTypeLinkingResponse.NMaxLimitEngland ?? 0;

            case NMP.Commons.Enums.FarmCountry.Wales:
                return cropTypeLinkingResponse.NMaxLimitWales ?? 0;

            case NMP.Commons.Enums.FarmCountry.Scotland:
                return cropTypeLinkingResponse.NMaxLimitEngland ?? 0;

            default:
                return 0;
        }

    }

    private static void RemoveCropsForScotland(List<HarvestYearPlanResponse> cropTypeList)
    {
        cropTypeList.RemoveAll(x => x.CropTypeID == (int)NMP.Commons.Enums.CropTypes.Other);
        cropTypeList.RemoveAll(x => x.CropTypeID == (int)NMP.Commons.Enums.CropTypes.Willow);
        cropTypeList.RemoveAll(x => x.CropTypeID == (int)NMP.Commons.Enums.CropTypes.Sunflowers);
        cropTypeList.RemoveAll(x => x.CropTypeID == (int)NMP.Commons.Enums.CropTypes.Miscanthus);
    }

    private async Task<bool> IsAnyCropTypeForAverageYield(ReportViewModel model)
    {
        bool IsAnyCropTypeForAverageYield = false;
        (List<ScotlandNMaxValue>? scotlandNMaxValue, _) = await _scotlandNMaxValueLogic.FetchAllScotlandNMaxValue();
        if (scotlandNMaxValue != null && scotlandNMaxValue.Count > 0)
        {
            scotlandNMaxValue = RemoveCropWithNoYieldAjustment(scotlandNMaxValue);
            if (model.CropTypeList != null && model.CropTypeList.Count > 0 && scotlandNMaxValue.Any(x => model.CropTypeList.Any(c => Convert.ToInt32(c) == x.CropTypeID)))
            {
                IsAnyCropTypeForAverageYield = true;
            }
        }
        return IsAnyCropTypeForAverageYield;
    }
    private static List<ScotlandNMaxValue> RemoveCropWithNoYieldAjustment(List<ScotlandNMaxValue> scotlandNMaxValues)
    {
        //excluding wholecrops start
        scotlandNMaxValues.RemoveAll(x => x.CropTypeID == (int)NMP.Commons.Enums.CropTypes.WholecropSpringBarley);
        scotlandNMaxValues.RemoveAll(x => x.CropTypeID == (int)NMP.Commons.Enums.CropTypes.WholecropSpringOats);
        scotlandNMaxValues.RemoveAll(x => x.CropTypeID == (int)NMP.Commons.Enums.CropTypes.WholecropSpringWheat);

        scotlandNMaxValues.RemoveAll(x => x.CropTypeID == (int)NMP.Commons.Enums.CropTypes.WholecropWinterBarley);
        scotlandNMaxValues.RemoveAll(x => x.CropTypeID == (int)NMP.Commons.Enums.CropTypes.WholecropWinterOats);
        scotlandNMaxValues.RemoveAll(x => x.CropTypeID == (int)NMP.Commons.Enums.CropTypes.WholecropWinterWheat);
        //excluding wholecrops end

        scotlandNMaxValues.RemoveAll(x => x.CropTypeID == (int)NMP.Commons.Enums.CropTypes.SpringRye);
        scotlandNMaxValues.RemoveAll(x => x.CropTypeID == (int)NMP.Commons.Enums.CropTypes.ForageSpringRye);
        scotlandNMaxValues.RemoveAll(x => x.CropTypeID == (int)NMP.Commons.Enums.CropTypes.SpringRyeUndersown);

        scotlandNMaxValues.RemoveAll(x => x.CropTypeID == (int)NMP.Commons.Enums.CropTypes.SpringTriticale);
        scotlandNMaxValues.RemoveAll(x => x.CropTypeID == (int)NMP.Commons.Enums.CropTypes.ForageSpringTriticale);
        scotlandNMaxValues.RemoveAll(x => x.CropTypeID == (int)NMP.Commons.Enums.CropTypes.TriticaleSpringUndersown);

        scotlandNMaxValues.RemoveAll(x => x.CropTypeID == (int)NMP.Commons.Enums.CropTypes.PotatoVarietyGroup1);
        scotlandNMaxValues.RemoveAll(x => x.CropTypeID == (int)NMP.Commons.Enums.CropTypes.PotatoVarietyGroup2);
        scotlandNMaxValues.RemoveAll(x => x.CropTypeID == (int)NMP.Commons.Enums.CropTypes.PotatoVarietyGroup3);
        scotlandNMaxValues.RemoveAll(x => x.CropTypeID == (int)NMP.Commons.Enums.CropTypes.PotatoVarietyGroup4);

        return scotlandNMaxValues;
    }

    private static ReportViewModel BindCropTypeListForAverageYield(ReportViewModel model)
    {

        model.FarmAverageYields = new List<FarmAverageYieldsViewModel>();
        foreach (string cropTypeId in model.CropTypeList)
        {
            if (Convert.ToInt32(cropTypeId) != -(int)NMP.Commons.Enums.CropTypes.WinterOilseedRape)
            {
                int? cropTypeGroupId = GetFirstCropTypeIdForYieldAdjustment(Convert.ToInt32(cropTypeId));
                string cropGroupName = GetGroupName(Convert.ToInt32(cropTypeId), model.Country.Value);
                if (!string.IsNullOrWhiteSpace(cropGroupName) && cropTypeGroupId != null)
                {
                    model.FarmAverageYields.Add(new FarmAverageYieldsViewModel
                    {
                        CropGroupName = cropGroupName,
                        CropTypeID = Convert.ToInt32(cropTypeGroupId),
                        FarmID = model.FarmId.Value,
                        HarvestYear = model.Year.Value
                    });
                }
            }

        }
        return model;
    }

    private static void RemoveCropTypeWithNoYieldAdjustment(Dictionary<string, int[]> cropGroups)
    {
        cropGroups.Remove(Resource.lblSpringTriticale);
        cropGroups.Remove(Resource.lblSpringRye);
        cropGroups.Remove(Resource.lblPotatoes);

    }

    [HttpGet]
    public IActionResult FarmAverageYieldAdjustment(Guid? sessionId)
    {
        _logger.LogTrace("Report Controller : FarmAverageYieldAdjustment() action called");
        ReportViewModel? model = GetReportDataFromSession(sessionId);
        if (model == null)
        {
            return RedirectToAction(_farmListAction, "Farm", new {sessionId=sessionId});
        }
        model = BindCropTypeListForAverageYield(model);
        BindNMPTFarmIdAndNameForNavigation(model);
        if (model.FarmAverageYields != null)
        {
            ViewBag.AverageYieldCropTypeList = model.FarmAverageYields.Select(x => x.CropGroupName).ToList();
        }
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> FarmAverageYieldAdjustment(ReportViewModel model)
    {
        _logger.LogTrace("Report Controller : FarmAverageYieldAdjustment() post action called");
        try
        {
            if (model.IsFarmAverageYieldAdjustment == null)
            {
                ModelState.AddModelError("IsFarmAverageYieldAdjustment", Resource.MsgSelectAnOptionBeforeContinuing);
            }
            BindNMPTFarmIdAndNameForNavigation(model);

            if (!ModelState.IsValid)
            {
                model = BindCropTypeListForAverageYield(model);
                if (model.FarmAverageYields != null)
                {
                    ViewBag.AverageYieldCropTypeList = model.FarmAverageYields.Select(x => x.CropGroupName).ToList();
                }
                return View(model);
            }

            SetReportDataToSession(model);

            if (model.IsFarmAverageYieldAdjustment != null)
            {
                if (model.IsFarmAverageYieldAdjustment.Value)
                {
                    return RedirectToAction("FarmAverageYieldValues", new { sessionId = model.SessionId });
                }
                else if (!model.IsFarmAverageYieldAdjustment.Value)
                {
                    model.FarmAverageYields = await BindFarmAverageYieldList(model, model.IsFarmAverageYieldAdjustment.Value);

                    (_, Error? error) = await CreateFarmAveragYield(model);
                    if (error == null)
                    {
                        return RedirectToAction("NMaxReport", new { sessionId = model.SessionId });
                    }
                    else
                    {
                        TempData["ErrorOnFarmAverageYieldAdjustment"] = error.Message;
                        return View(model);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in FarmAverageYieldAdjustment() post action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["ErrorOnFarmAverageYieldAdjustment"] = ex.Message;
            return View(model);
        }

        return View(model);
    }


    private async Task<List<FarmAverageYieldsViewModel>?> BindFarmAverageYieldList(ReportViewModel model, bool isFarmAverageYieldAdjustment)
    {
        (List<FarmAverageYields>? farmAverageYieldList, _) = await _farmLogic.FetchFarmAverageYieldByFarmIdAndHarvestYear(model.FarmId.Value, model.Year.Value);
        if (farmAverageYieldList != null && farmAverageYieldList.Count > 0)
        {
            foreach (var farmAverageYield in farmAverageYieldList)
            {
                FarmAverageYieldsViewModel farmAverageYieldData = model.FarmAverageYields.FirstOrDefault(x => x.CropTypeID == farmAverageYield.CropTypeID);
                if (farmAverageYieldData != null)
                {

                    farmAverageYieldData.AverageYield = isFarmAverageYieldAdjustment ? farmAverageYield.AverageYield : null;
                }
            }

        }
        model.FarmAverageYields?.RemoveAll(x => x.CropTypeID == -(int)NMP.Commons.Enums.CropTypes.WinterOilseedRape);
        return model.FarmAverageYields;

    }

    [HttpGet]
    public async Task<IActionResult> FarmAverageYieldValues(Guid? sessionId)
    {
        _logger.LogTrace("Report Controller : FarmAverageYieldValues() action called");
        ReportViewModel? model = GetReportDataFromSession(sessionId);
        if (model == null)
        {
            return RedirectToAction(_farmListAction, "Farm", new {sessionId=sessionId});
        }
        BindNMPTFarmIdAndNameForNavigation(model);
        //fetch data from [FarmAverageYields]
        model.FarmAverageYields = await BindFarmAverageYieldList(model, model.IsFarmAverageYieldAdjustment.Value);
        SetReportDataToSession(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> FarmAverageYieldValues(ReportViewModel model)
    {
        _logger.LogTrace("Report Controller : FarmAverageYieldValues() post action called");
        try
        {
            ValidateFarmAverageVales(model);
            BindNMPTFarmIdAndNameForNavigation(model);
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            SetReportDataToSession(model);
            (_, Error? error) = await CreateFarmAveragYield(model);
            if (error == null)
            {
                return RedirectToAction("NMaxReport", new {sessionId=model.SessionId});
            }
            else
            {
                TempData["ErrorOnFarmAverageYieldValue"] = error.Message;
                return View(model);
            }
        }
        catch (Exception ex)
        {
            _logger.LogTrace(ex, "Report Controller : Exception in FarmAverageYieldValues() post action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
            TempData["ErrorOnFarmAverageYieldValue"] = ex.Message;
            return View(model);
        }
    }

    private async Task<ReportViewModel> GetFarmByEncryptedFarmId(string? f, string? h)
    {
        ReportViewModel model = new ReportViewModel();
        if (!string.IsNullOrWhiteSpace(f))
        {
            model.EncryptedFarmId = f;
            model.FarmId = Convert.ToInt32(_farmDataProtector.Unprotect(model.EncryptedFarmId.ToString()));
            (FarmResponse? farm, _) = await _farmLogic.FetchFarmByIdAsync(model.FarmId.Value);
            if (farm != null)
            {
                model.FarmName = farm.Name;
                model.Country = farm.CountryID;
                model.FarmRB209CountryID = farm.RB209CountryID;
            }
        }
        if (!string.IsNullOrWhiteSpace(h))
        {
            model.IsComingFromPlan = true;
            model.EncryptedHarvestYear = h;
            model.Year = Convert.ToInt32(_farmDataProtector.Unprotect(model.EncryptedHarvestYear.ToString()));
        }
        else
        {
            model.IsComingFromPlan = false;
        }
        return model;
    }
    private void ValidateFarmAverageVales(ReportViewModel model)
    {
        if (model.FarmAverageYields != null)
        {
            for (int i = 0; i < model.FarmAverageYields.Count; i++)
            {
                var farmAverageYield = model.FarmAverageYields[i];

                if (farmAverageYield.AverageYield != null)
                {
                    if (farmAverageYield.AverageYield < 0 || farmAverageYield.AverageYield > 9999)
                    {
                        ModelState.AddModelError(
                        $"FarmAverageYields[{i}].AverageYield",
                        string.Format(Resource.MsgEnterAValueBetweenValue, 0, 9999)
                    );
                    }
                    if (decimal.Round(farmAverageYield.AverageYield.Value, 1) != farmAverageYield.AverageYield)
                    {
                        ModelState.AddModelError($"FarmAverageYields[{i}].AverageYield", string.Format(Resource.MsgEnterAnAmountBetweenXAndYWithOneDecimalPlaces, 0, 9999));
                    }
                }
            }
        }
    }
    private async Task<(List<FarmAverageYields>?, Error?)> CreateFarmAveragYield(ReportViewModel model)
    {
        List<FarmAverageYields> farmAverageYieldList = CreateFarmAverageYieldListForAdd(model);
        List<FarmAverageYields>? farmAverageYieldData = null; Error? error = null;
        if (farmAverageYieldList.Count > 0)
        {
            (farmAverageYieldData, error) = await _farmLogic.AddFarmAverageYieldsAsync(farmAverageYieldList);
        }
        return (farmAverageYieldData, error);
    }
    private List<FarmAverageYields> CreateFarmAverageYieldListForAdd(ReportViewModel model)
    {
        var result = new List<FarmAverageYields>();

        if (model?.FarmAverageYields == null || !model.FarmId.HasValue || !model.Year.HasValue)
            return result;

        var cropGroups = GetNmaxReportCropGroupsForScotland();

        var yieldLookup = model.FarmAverageYields
            .GroupBy(x => x.CropTypeID)
            .ToDictionary(g => g.Key, g => g.First());
        foreach (var values in cropGroups.Select(group => group.Value))
        {
            int cropTypeForFilter = values[0];

            if (!yieldLookup.TryGetValue(cropTypeForFilter, out var farmAverageYieldData))
                continue;

            foreach (var cropTypeId in values)
            {
                result.Add(new FarmAverageYields
                {
                    CropTypeID = cropTypeId,
                    FarmID = model.FarmId.Value,
                    HarvestYear = model.Year.Value,
                    AverageYield = farmAverageYieldData.AverageYield
                });
            }
        }

        return result;
    }

    private static void MapFarmManureValues(ReportViewModel model, FarmManureTypeResponse? farmManure)
    {
        model.ManureType.DryMatter = farmManure.DryMatter;
        model.ManureType.TotalN = farmManure.TotalN;
        model.ManureType.NH4N = farmManure.NH4N;
        model.ManureType.Uric = farmManure.Uric;
        model.ManureType.NO3N = farmManure.NO3N;
        model.ManureType.P2O5 = farmManure.P2O5;
        model.ManureType.K2O = farmManure.K2O;
        model.ManureType.SO3 = farmManure.SO3;
        model.ManureType.MgO = farmManure.MgO;
        model.DefaultFarmManureValueDate = farmManure.ModifiedOn == null ? farmManure.CreatedOn : farmManure.ModifiedOn;

    }

#pragma warning disable S6967
    public async Task<WinterOilseedAutumnSpring> WinterOilseedRapeAutumnSpringCheck(int year, int cropId)
    {
        var startDate = new DateTime(year - 1, 8, 1, 0, 0, 0, DateTimeKind.Unspecified);
        var endDate = new DateTime(year - 1, 12, 31, 0, 0, 0, DateTimeKind.Unspecified);
        var result = new WinterOilseedAutumnSpring();
        var (response, error) = await _reportLogic.FetchOrganicManureFertiliserByCropId(cropId);
        if (!string.IsNullOrWhiteSpace(error?.Message) || response == null)
            return result;

        var fertilisers = response.FertiliserManures ?? Enumerable.Empty<FertiliserManure>();

        // Any application in autumn range
        bool hasAutumnFertiliser = fertilisers.Any(x => x.ApplicationDate.HasValue && x.ApplicationDate.Value >= startDate && x.ApplicationDate.Value <= endDate);

        // Any application after Dec 31 is Spring
        bool hasSpringFertiliser = fertilisers.Any(x => x.ApplicationDate.HasValue && x.ApplicationDate.Value > endDate);

        // Organic manure always Spring
        bool hasOrganicManure = response.OrganicManures?.Any() == true;

        if (hasAutumnFertiliser)
            result.IsAutumnOnly = true;

        if (hasSpringFertiliser || hasOrganicManure)
            result.IsSpringOnly = true;

        if (result.IsAutumnOnly && result.IsSpringOnly)
        {
            result.IsAutumnOnly = false;
            result.IsSpringOnly = false;
            result.IsAutumnSpringBoth = true;
        }

        return result;
    }
#pragma warning restore S6967

    private async Task SetViewBagDataForExportFieldsOrCropType(ReportViewModel model)
    {
        Error? error = null;
        if (model.Year.HasValue)
        {
            ViewBag.EncryptedYear = _farmDataProtector.Protect(model.Year.Value.ToString());
        }
        if ((model.IsComingFromPlan.HasValue && (!model.IsComingFromPlan.Value)))
        {
            (error, List<Field> fields) = await _fieldLogic.FetchFieldByFarmId(model.FarmId.Value, Resource.lblTrue);
            if (string.IsNullOrWhiteSpace(error?.Message))
            {
                if (fields.Count > 0)
                {
                    int fieldCount = await FieldCount(fields, model);
                    if (fields.Count == fieldCount)
                    {
                        ViewBag.NoPlan = string.Format(Resource.lblYouHaveNotEnteredAnyCropInformation, model.Year);
                    }
                }
                else
                {
                    ViewBag.NoField = string.Format(Resource.lblYouHaveNotEnteredAnyField, model.Year);
                }
            }
        }
    }
    private void ValidateFieldOrCropSelection(ReportViewModel model)
    {
        if (model.FieldAndPlanReportOption != null && model.FieldAndPlanReportOption == (int)NMP.Commons.Enums.FieldAndPlanReportOption.CropFieldManagementReport)
        {
            if (model.FieldList == null || model.FieldList.Count == 0)
            {
                ModelState.AddModelError("FieldList", string.Format(Resource.MsgSelectANameOfFieldBeforeContinuing, Resource.lblField.ToLower()));
            }
        }
        else
        {
            if (model.CropTypeList == null || model.CropTypeList.Count == 0)
            {
                ModelState.AddModelError("CropTypeList", string.Format(Resource.MsgSelectANameOfFieldBeforeContinuing, Resource.lblCropType.ToLower()));
            }
        }
    }
    private async Task<int> FieldCount(List<Field> fields, ReportViewModel model)
    {
        int fieldCount = 0;
        foreach (var field in fields)
        {
            List<Crop> cropList = await _cropLogic.FetchCropsByFieldId(field.ID.Value);

            cropList = cropList.Where(x => x.Year == model.Year).ToList();
            if (cropList.Count == 0)
            {
                fieldCount++;
            }
        }
        return fieldCount;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateNutrientValues(ReportViewModel model)
    {
        ValidatePropertiesForManualNutrientValue();
        ValidateManualNutrientValuesIfNull(model);

        ValidateManualNutrientMinMaxValues(model);
        if (!ModelState.IsValid)
        {

            return View(_livestockManualNutrientValue, model);
        }

        await BindNutrientValuesForDryMatterUpdate(model);

        _reportLogic.SetLivestockDataToSession(model);
        ModelState.Clear();
        return View(_livestockManualNutrientValue, model);
    }

    private async Task BindNutrientValuesForDryMatterUpdate(ReportViewModel model)
    {
        var manureNutrientResponse = new ManureNutrientResponse
        {
            id = model.ManureTypeId.Value,
            dryMatter = model.DryMatterPercent.Value,
            totalN = model.N.Value,
            uric = model.UricAcid.Value,
            p2O5 = model.P2O5.Value,
            k2O = model.K2O.Value,
            sO3 = model.SO3.Value,
            mgO = model.MgO.Value
        };

        var (result, _) =
            await _mannerLogic.CalculateDefaultNutrientValueBasedOnDryMatter(manureNutrientResponse);

        if (result != null)
        {
            UpdateModelWithNutrients(model, result);
        }
    }

    private static void UpdateModelWithNutrients(
    ReportViewModel model,
    ManureNutrientResponse result)
    {
        model.N = RoundToTwoDecimalPlaces(result.totalN);
        model.NO3N = RoundToTwoDecimalPlaces(result.nO3N);
        model.NH4N = RoundToTwoDecimalPlaces(result.nH4N);
        model.UricAcid = RoundToTwoDecimalPlaces(result.uric);
        model.P2O5 = RoundToTwoDecimalPlaces(result.p2O5);
        model.K2O = RoundToTwoDecimalPlaces(result.k2O);
        model.SO3 = RoundToTwoDecimalPlaces(result.sO3);
        model.MgO = RoundToTwoDecimalPlaces(result.mgO);

        model.DryMatterPercent = result.dryMatter;
        model.IsCalculateBasedOnDryMatter = true;
    }

    private static decimal RoundToTwoDecimalPlaces(decimal value)
    {
        return Math.Round(value, 2);
    }
}