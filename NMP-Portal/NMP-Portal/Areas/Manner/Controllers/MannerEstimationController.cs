using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Identity.Client;
using Microsoft.VisualBasic.FileIO;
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
using NMP.Portal.Controllers;
using NMP.Portal.Helpers;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Security.Claims;
using System.Threading.Tasks;
using static Microsoft.ApplicationInsights.MetricDimensionNames.TelemetryContext;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;
using static System.Net.Mime.MediaTypeNames;

namespace NMP.Portal.Areas.Manner.Controllers
{

    [Area("Manner")]
    [Route("[area]/[controller]")]
    [Authorize]
    public class MannerEstimationController(ILogger<MannerEstimationController> logger, IMannerEstimationLogic mannerEstimationLogic, IDataProtectionProvider dataProtectionProvider, IMannerEstimationLogicDependencies dependencies) : Controller
    {
        private readonly ILogger<MannerEstimationController> _logger = logger;
        private readonly IMannerEstimationLogic _mannerEstimationLogic = mannerEstimationLogic;

        private readonly IOrganicManureLogic _organicManureLogic = dependencies.OrganicManureLogic;
        private readonly IFarmLogic _farmLogic = dependencies.FarmLogic;
        private readonly ICropLogic _cropLogic = dependencies.CropLogic;
        private readonly IFieldLogic _fieldLogic = dependencies.FieldLogic;
        private readonly IMannerLogic _mannerLogic = dependencies.MannerLogic;
        private readonly IWarningLogic _warningLogic = dependencies.WarningLogic;

        private const string _updateFieldOrCropDataActionName = "UpdateFieldOrCropData";
        private readonly IDataProtector _mannerEstimationProtector = dataProtectionProvider.CreateProtector("NMP.Portal.Controllers.MannerEstimationController");
        private const string _mannerEstimationSessionName = "MannerEstimation";
        private const string _mannerEstimationKey = "MannerEstimation";
        private const string _mannerEstimationControllerForLog = "MannerEstimation  Controller : ";
        private const string _organisationId = "organisationId";
        private const string _sowingDate = "SowingDate";
        private const string _applicationDateKey = "ApplicationDate";
        private const string _dryMatterPercentKey = "DryMatterPercent";
        private const string _applicationRateMethodAction = "ApplicationRateMethod";
        private const string _incorporationMethodAction = "IncorporationMethod";
        private const string _applicationRateKey = "ApplicationRate";
        private const string _farmNameKey = "FarmName";
        private const string _areaKey = "AreaSpread";
        private const string _quantityKey = "ManureQuantity";
        private const string _dateStringLiteral = "yyyy-MM-dd";
        private const string _conditionsAffectingNutrients = "ConditionsAffectingNutrients";
        private const string _soilDrainageEndDateKey = "SoilDrainageEndDate";
        private const string _totalRainfallKey = "TotalRainfall";
        private const string _autumnCropNitrogenUptakeKey = "AutumnCropNitrogenUptake";
        private const string _nutrientProductErrorKey = "NutrientProductError";
        private const string _mannerEstimationResultKey = "MannerEstimationResult";
        private const string _mannerEstimationResultErrorKey = "MannerEstimationResultError";
        private const string _nitrogenKey = "N";
        private const string _ammoniaKey = "NH4N";
        private const string _uricAcidKey = "UricAcid";
        private const string _nO3NKey = "NO3N";
        private const string _p2O5Key = "P2O5";
        private const string _k2OKey = "K2O";
        private const string _sO3Key = "SO3";
        private const string _mgOKey = "MgO";
        private const string _updateApplicationDataActionName = "UpdateApplicationData";
        private const string _mannerHubPageAction = "MannerHubPage";
        private const string _dateFormat = "d MMMM yyyy";
        private const string _manualNutrientValuesKey = "ManualNutrientValues";
        private const string _conditionsAffectingNutrientsErrorKey = "ConditionsAffectingNutrientsError";
        private const string _fieldNameKey = "FieldName";
        private const string _topSoilKey = "TopSoil";
        private const string _subSoilKey = "SubSoil";
        private const string _cropGroupKey = "CropGroup";
        private const string _cropTypeKey = "CropType";
        private const string _isFarmOrganicKey = "IsFarmOrganic";
        private const string _nameKey = "Name";
        private const string _removeEstimationsKey = "RemoveEstimations";
        private const string _removeMannerFarmKey = "RemoveMannerFarm";
        private const string _mannerFarmListKey = "MannerFarmList";
        private const string _manureGroupKey = "ManureGroup";

        [HttpGet("Index")]
        public IActionResult Index()
        {
            return View();
        }
        [HttpGet("RedirectToDashboard")]
        public IActionResult RedirectToDashboard()
        {
            return RedirectToAction("Index", "Dashboard", new { area = "" });
        }
        [HttpGet("MannerHubPage")]
        public async Task<IActionResult> MannerHubPage(string? q, string? r, string? s)
        {
            if (!string.IsNullOrWhiteSpace(q))
            {
                int mannerFarmId = Convert.ToInt32(_mannerEstimationProtector.Unprotect(q));
                (MannerFarmViewModel? mannerFarm, _) = await _mannerEstimationLogic.FetchMannerFarmById(mannerFarmId);
                if (mannerFarm != null)
                {
                    ViewBag.MannerFarmName = mannerFarm.Name;
                }
                (List<MannerEstimationSummaryViewModel>? mannerEstimateList, Error? error) = await _mannerEstimationLogic.FetchMannerEstimateByFarmId(mannerFarmId);
                if (string.IsNullOrWhiteSpace(error?.Message) && mannerEstimateList?.Count > 0)
                {
                    BindEncryptedIdForMannerHubPage(mannerEstimateList);
                    ViewBag.EncryptedMannerFarmId = _mannerEstimationProtector.Protect(mannerFarmId.ToString());
                    ViewBag.MannerEstimations = mannerEstimateList.OrderByDescending(x => x.ModifiedOn ?? x.CreatedOn).ToList();
                }
                ViewBag.MannerFarmId = q;
                ViewBag.NameAction = _mannerEstimationProtector.Protect(_nameKey);
                ViewBag.MannerEstimationResultAction = _mannerEstimationProtector.Protect(_mannerEstimationResultKey);
                ViewBag.RemoveEstimationAction = _mannerEstimationProtector.Protect(_removeEstimationsKey);

            }
            if (!string.IsNullOrWhiteSpace(r))
            {
                ViewBag.Success = _mannerEstimationProtector.Unprotect(r);
            }
            if (!string.IsNullOrWhiteSpace(s))
            {
                ViewBag.SuccessForCopyEstimate = _mannerEstimationProtector.Unprotect(s);
            }

            if (!string.IsNullOrWhiteSpace(q) || !string.IsNullOrWhiteSpace(r))
            {
                return View();
            }
            return View();
        }


        private void BindEncryptedIdForMannerHubPage(List<MannerEstimationSummaryViewModel> mannerEstimateList)
        {
            foreach (var estimation in mannerEstimateList)
            {
                estimation.EncryptedId = _mannerEstimationProtector.Protect(estimation.ID.ToString());
            }
        }
        [HttpGet("MannerEstimationCancel")]
        public async Task<IActionResult> MannerEstimationCancel()
        {
            _logger.LogTrace("MannerEstimation Controller : MannerEstimationCancel() action called");

            MannerEstimationViewModel? mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession();
            if (mannerEstimationViewModel != null && !string.IsNullOrWhiteSpace(mannerEstimationViewModel.EncryptedMannerFarmId))
            {
                return RedirectToAction(_mannerHubPageAction, new { sid = mannerEstimationViewModel.SessionId, q = mannerEstimationViewModel.EncryptedMannerFarmId });
            }
            return RedirectToAction("MannerFarmList");
        }


        private void BindFarmNameAndId(MannerEstimationViewModel model)
        {
            ViewBag.MannerFarmName = model.FarmName;
            ViewBag.MannerFarmId = model.EncryptedMannerFarmId;
        }
        private void BindMannerFarmNameAndIdOnNavigation(string sid)
        {
            MannerEstimationViewModel? mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession(sid);
            if (mannerEstimationViewModel != null)
            {
                BindFarmNameAndId(mannerEstimationViewModel);
            }
        }

        [HttpGet("FarmName/{sid?}")]
        public async Task<IActionResult> FarmName(string? sid)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} FarmName() action called");
            BindSessionIdInViewBeg(sid);
            MannerEstimationStep1ViewModel? model = _mannerEstimationLogic.GetMannerEstimationStep1();
            if (model == null)
            {
                return RedirectToDashboard();
            }
            (_, bool isAnyFarmExists) = await BindAllFarmList();
            if (isAnyFarmExists)
            {
                model.IsFarmCopied = true;
            }
            ViewBag.IsBack = _mannerEstimationProtector.Protect(Resource.lblTrue);

            BindMannerFarmNameAndIdOnNavigation(sid);
            return View(model);
        }


        [HttpPost("FarmName/{sessionId?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> FarmName([FromRoute] string? sessionId, MannerEstimationStep1ViewModel model)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} FarmName() post action called");
            ViewBag.IsBack = _mannerEstimationProtector.Protect(Resource.lblTrue);

            await ValidationForFarmName(model);
            (_, bool isAnyFarmExists) = await BindAllFarmList();
            if (isAnyFarmExists)
            {
                model.IsFarmCopied = true;
            }
            BindSessionIdInViewBeg(sessionId);
            if (!ModelState.IsValid)
            {
                BindMannerFarmNameAndIdOnNavigation(sessionId);
                MannerEstimationStep1ViewModel? mannerEstimationStep1ViewModel = _mannerEstimationLogic.GetMannerEstimationStep1();
                if (mannerEstimationStep1ViewModel == null)
                {
                    _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in FarmName() action");
                    return RedirectToDashboard();
                }
                mannerEstimationStep1ViewModel.IsFarmCopied = isAnyFarmExists;
                return View(mannerEstimationStep1ViewModel);
            }

            _mannerEstimationLogic.SetMannerEstimationStep1(model);

            return RedirectToAction("Country", new { sid = sessionId.ToString() });
        }

        private async Task ValidationForFarmName(MannerEstimationStep1ViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.FarmName))
            {
                ModelState.AddModelError(_farmNameKey, Resource.MsgEnterTheFarmName);
            }
            Guid organisationId = GetOrganisationId();
            bool isExist = await _mannerEstimationLogic.FetchIsExistMannerFarmByOrgIdAndName(organisationId, model.FarmName);
            if (isExist)
            {
                ModelState.AddModelError(_farmNameKey, Resource.MsgFarmNameAlreadyExist);
            }
        }

        [HttpGet("Country/{sid?}")]
        public async Task<IActionResult> Country(string? sid, string? q)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog}  Country() action called");
            BindSessionIdInViewBeg(sid);
            if (!string.IsNullOrWhiteSpace(q))
            {
                await BindFarmFieldOrCropDataUpdate(q);
            }
            MannerEstimationStep2ViewModel? model = _mannerEstimationLogic.GetMannerEstimationStep2();
            try
            {
                if (model == null)
                {
                    _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in Country() action");
                    return RedirectToDashboard();
                }

                ViewBag.CountryList = await _farmLogic.FetchCountryAsync();

                BindMannerFarmNameAndIdOnNavigation(sid);
                return View(model);
            }
            catch (HttpRequestException hre)
            {
                _logger.LogError(hre, $"{_mannerEstimationControllerForLog}  HttpRequestException in Country() action");
                return Functions.RedirectToErrorHandler((int)(hre.StatusCode ?? HttpStatusCode.InternalServerError));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{_mannerEstimationControllerForLog}  Exception in Country() action");
                return Functions.RedirectToErrorHandler((int)HttpStatusCode.InternalServerError);
            }
        }


        [HttpPost("Country/{sessionId?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Country([FromRoute] string? sessionId, MannerEstimationStep2ViewModel model)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog}  Country() post action called");

            try
            {
                if (model.CountryID == 0)
                {
                    ModelState.AddModelError("CountryID", Resource.MsgSelectTheCountryTheFarmIsIn);
                }
                BindSessionIdInViewBeg(sessionId);
                if (!ModelState.IsValid)
                {
                    MannerEstimationStep2ViewModel? mannerEstimationStep2ViewModel = _mannerEstimationLogic.GetMannerEstimationStep2();
                    if (mannerEstimationStep2ViewModel == null)
                    {
                        _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in Country() action");
                        return RedirectToDashboard();
                    }
                    ViewBag.CountryList = await _farmLogic.FetchCountryAsync();
                    BindMannerFarmNameAndIdOnNavigation(sessionId);
                    return View("Country", mannerEstimationStep2ViewModel);
                }

                await _mannerEstimationLogic.SetMannerEstimationStep2(model);
                return RedirectToAction("PostCode", new { sid = sessionId });
            }
            catch (HttpRequestException hre)
            {
                _logger.LogError(hre, $"{_mannerEstimationControllerForLog}  HttpRequestException in Country() action");
                return Functions.RedirectToErrorHandler((int)(hre.StatusCode ?? HttpStatusCode.InternalServerError));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{_mannerEstimationControllerForLog}  Exception in Country() post action");
                return Functions.RedirectToErrorHandler((int)HttpStatusCode.InternalServerError);
            }

        }


        [HttpGet("PostCode/{sid?}")]
        public async Task<IActionResult> PostCode(string? sid, string? q)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog}  PostCode() action called");
            if (!string.IsNullOrWhiteSpace(q))
            {
                await BindFarmFieldOrCropDataUpdate(q);
            }
            BindSessionIdInViewBeg(sid);
            MannerEstimationStep3ViewModel? model = _mannerEstimationLogic.GetMannerEstimationStep3();

            if (model == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog}  Session not found in PostCode() action");
                return RedirectToDashboard();
            }

            BindMannerFarmNameAndIdOnNavigation(sid);
            return View(model);
        }
        [HttpPost("PostCode/{sessionId?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PostCode([FromRoute] string? sessionId, MannerEstimationStep3ViewModel model)
        {

            _logger.LogTrace($"{_mannerEstimationControllerForLog} PostCode() post action called");
            try
            {
                if (model.Postcode == null)
                {
                    ModelState.AddModelError("Postcode", Resource.MsgEnterTheFarmPostcode);
                }
                BindSessionIdInViewBeg(sessionId);
                BindMannerFarmNameAndIdOnNavigation(sessionId);
                if (!ModelState.IsValid)
                {
                    MannerEstimationStep3ViewModel? mannerEstimationStep3 = _mannerEstimationLogic.GetMannerEstimationStep3();
                    if (mannerEstimationStep3 == null)
                    {
                        _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in Postcode() action");
                        return RedirectToDashboard();
                    }
                    mannerEstimationStep3.Postcode = model.Postcode;
                    return View(mannerEstimationStep3);
                }

                await _mannerEstimationLogic.SetMannerEstimationStep3(model);
                return RedirectToAction("AverageAnnualRainfall", new { sid = sessionId });
            }
            catch (HttpRequestException hre)
            {
                _logger.LogError(hre, $"{_mannerEstimationControllerForLog} HttpRequestException in PostCode()");
                return Functions.RedirectToErrorHandler((int)(hre.StatusCode ?? HttpStatusCode.InternalServerError));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{_mannerEstimationControllerForLog} Exception in PostCode()");
                return Functions.RedirectToErrorHandler((int)HttpStatusCode.InternalServerError);
            }
        }


        [HttpGet("AverageAnnualRainfall/{sid?}")]
        public async Task<IActionResult> AverageAnnualRainfall(string? sid, string? q)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} AverageAnnualRainfall() action called");

            try
            {
                BindSessionIdInViewBeg(sid);
                if (!string.IsNullOrWhiteSpace(q))
                {
                    await BindFarmFieldOrCropDataUpdate(q);
                }
                MannerEstimationStep4ViewModel? model = await _mannerEstimationLogic.GetMannerEstimationStep4();
                if (model == null)
                {
                    _logger.LogError($"{_mannerEstimationControllerForLog}  Session not found in AverageAnnualRainfall() action");
                    return RedirectToDashboard();
                }
                return RedirectToAction(_isFarmOrganicKey, new { sid = sid });


            }
            catch (HttpRequestException hre)
            {
                _logger.LogError(hre, $"{_mannerEstimationControllerForLog}  HttpRequestException in AverageAnnualRainfall() action");
                return Functions.RedirectToErrorHandler((int)(hre.StatusCode ?? HttpStatusCode.InternalServerError));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{_mannerEstimationControllerForLog}  Exception in AverageAnnualRainfall() action");
                return Functions.RedirectToErrorHandler((int)HttpStatusCode.InternalServerError);
            }
        }


        [HttpPost("AverageAnnualRainfall/{sessionId?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AverageAnnualRainfall([FromRoute] string? sessionId, MannerEstimationStep4ViewModel model)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} AverageAnnualRainfall() post action called");
            BindSessionIdInViewBeg(sessionId);

            if (!ModelState.IsValid)
            {
                BindMannerFarmNameAndIdOnNavigation(sessionId);
                MannerEstimationStep4ViewModel? mannerEstimationStep4ViewModel = await _mannerEstimationLogic.GetMannerEstimationStep4();
                if (mannerEstimationStep4ViewModel == null)
                {
                    _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in AverageAnnualRainfall() action");
                    return RedirectToDashboard();
                }
                return View(mannerEstimationStep4ViewModel);
            }

            return RedirectToAction(_isFarmOrganicKey, new { sid = sessionId });
        }

        [HttpGet("AverageAnnualRainfallManual/{sid?}")]
        public async Task<IActionResult> AverageAnnualRainfallManual(string? sid)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} AverageAnnualRainfallManual() action called");
            MannerEstimationStep4ViewModel? model = await _mannerEstimationLogic.GetMannerEstimationStep4();

            BindSessionIdInViewBeg(sid);
            if (model == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in AverageAnnualRainfallManual() action");
                return RedirectToDashboard();
            }
            BindMannerFarmNameAndIdOnNavigation(sid);

            return View(model);
        }

        [HttpPost("AverageAnnualRainfallManual/{sessionId?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AverageAnnualRainfallManual([FromRoute] string? sessionId, MannerEstimationStep4ViewModel model)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} AverageAnnualRainfallManual() post action called");
            ValidateRainfall(model);
            BindSessionIdInViewBeg(sessionId);

            if (!ModelState.IsValid)
            {
                BindMannerFarmNameAndIdOnNavigation(sessionId);
                MannerEstimationStep4ViewModel? mannerEstimationStep4ViewModel = await _mannerEstimationLogic.GetMannerEstimationStep4();
                if (mannerEstimationStep4ViewModel == null)
                {
                    _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in AverageAnnualRainfallManual() action");
                    return RedirectToDashboard();
                }
                return View(mannerEstimationStep4ViewModel);
            }
            await _mannerEstimationLogic.SetMannerEstimationStep4(model);

            return RedirectToAction(_isFarmOrganicKey, new { sid = sessionId });
        }

        private void ValidateRainfall(MannerEstimationStep4ViewModel model)
        {
            string key = Resource.lblAverageAnnualRainfallForError;
            if ((!ModelState.IsValid) && ModelState.ContainsKey(key))
            {
                var RainfallError = ModelState[key]?.Errors.Count > 0 ?
                                ModelState[key]?.Errors[0].ErrorMessage.ToString() : null;

                if (RainfallError != null)
                {
                    ModelState[key]?.Errors.Clear();
                    if (RainfallError.Equals(string.Format(Resource.lblEnterNumericValue, ModelState[key]?.RawValue, Resource.lblAverageAnnualRainfallForError)))
                    {
                        ModelState[key]?.Errors.Add(Resource.MsgEnterRainfallBetween1And3000);
                    }
                    else if (RainfallError.Equals(Resource.MsgTheValueIsInvalid))
                    {
                        ModelState.AddModelError(key, Resource.MsgEnterTheAverageAnnualRainfall);
                    }
                }
            }

            if (model.AverageAnnualRainfall < 1 || model.AverageAnnualRainfall > 3000)
            {
                ModelState.AddModelError(key, Resource.MsgEnterRainfallBetween1And3000);
            }
        }

        [HttpGet("FieldName/{sid?}")]
        public async Task<IActionResult> FieldName(string? sid, string? q)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} FieldName() action called");
            BindSessionIdInViewBeg(sid);
            if (!string.IsNullOrWhiteSpace(q))
            {
                await BindFarmFieldOrCropDataUpdate(q);
            }
            MannerEstimationStep5ViewModel? model = _mannerEstimationLogic.GetMannerEstimationStep5();

            if (model == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in FieldName() action");
                return RedirectToDashboard();
            }
            BindMannerFarmNameAndIdOnNavigation(sid);

            return View(model);
        }

        [HttpPost("FieldName/{sessionId?}")]
        [ValidateAntiForgeryToken]
        public IActionResult FieldName([FromRoute] string? sessionId, MannerEstimationStep5ViewModel model)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} FieldName() post action called");
            BindSessionIdInViewBeg(sessionId);

            if (string.IsNullOrWhiteSpace(model.FieldName))
            {
                ModelState.AddModelError(_fieldNameKey, Resource.MsgEnterTheFieldName);
            }

            if (!ModelState.IsValid)
            {
                BindMannerFarmNameAndIdOnNavigation(sessionId);
                model = _mannerEstimationLogic.GetMannerEstimationStep5();
                if (model == null)
                {
                    _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in FieldName() action");
                    return RedirectToDashboard();
                }
                return View(model);
            }

            _mannerEstimationLogic.SetMannerEstimationStep5(model);

            MannerEstimationViewModel? mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession();
            if (mannerEstimationViewModel == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in FieldName() action");
                return RedirectToDashboard();
            }
            return (!string.IsNullOrWhiteSpace(mannerEstimationViewModel.EncryptedMannerEstimationId)) ? RedirectToAction(_updateFieldOrCropDataActionName, new { sid = sessionId }) : RedirectToAction("NVZField", new { sid = sessionId });
        }

        [HttpGet("NVZField/{sid?}")]
        public async Task<IActionResult> NVZField(string? sid, string? q)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} NVZField() action called");
            BindSessionIdInViewBeg(sid);
            if (!string.IsNullOrWhiteSpace(q))
            {
                await BindFarmFieldOrCropDataUpdate(q);
            }
            MannerEstimationStep6ViewModel? model = _mannerEstimationLogic.GetMannerEstimationStep6();
            if (model == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in NVZField() action");
                return RedirectToDashboard();
            }
            MannerEstimationViewModel? mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession();
            if (mannerEstimationViewModel != null && mannerEstimationViewModel.MannerEstimationStep2 != null && mannerEstimationViewModel.MannerEstimationStep2.CountryID == (int)NMP.Commons.Enums.FarmCountry.Wales)
            {
                model.IsWithinNVZ = true;
                _mannerEstimationLogic.SetMannerEstimationStep6(model);
                return RedirectToAction(_topSoilKey, new { sid = sid });
            }
            BindMannerFarmNameAndIdOnNavigation(sid);

            return View(model);
        }
        [HttpPost("NVZField/{sessionId?}")]
        [ValidateAntiForgeryToken]
        public IActionResult NVZField([FromRoute] string? sessionId, MannerEstimationStep6ViewModel model)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} NVZField() post action called");
            BindSessionIdInViewBeg(sessionId);

            if (!model.IsWithinNVZ.HasValue)
            {
                ModelState.AddModelError("IsWithinNVZ", Resource.MsgSelectAnOptionBeforeContinuing);
            }

            if (!ModelState.IsValid)
            {
                BindMannerFarmNameAndIdOnNavigation(sessionId);
                model = _mannerEstimationLogic.GetMannerEstimationStep6();
                if (model == null)
                {
                    _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in NVZField() action");
                    return RedirectToDashboard();
                }
                return View(model);
            }

            _mannerEstimationLogic.SetMannerEstimationStep6(model);

            MannerEstimationViewModel? mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession();
            return (!string.IsNullOrWhiteSpace(mannerEstimationViewModel?.EncryptedMannerEstimationId)) ? RedirectToAction(_updateFieldOrCropDataActionName, new { sid = sessionId }) : RedirectToAction(_topSoilKey, new { sid = sessionId });
        }

        [HttpGet("SoilType/{sid?}")]
        public async Task<IActionResult> SoilType(string? sid, string? q)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} SoilType() action called");
            BindSessionIdInViewBeg(sid);
            if (!string.IsNullOrWhiteSpace(q))
            {
                await BindFarmFieldOrCropDataUpdate(q);
            }

            MannerEstimationStep7ViewModel? model = _mannerEstimationLogic.GetMannerEstimationStep7();
            if (model == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in SoilType() action");
                return RedirectToDashboard();
            }
            ViewBag.SoilTypesList = await _mannerLogic.FetchSoilTypesByRB209CountryId(model.FarmRB209CountryId);
            BindMannerFarmNameAndIdOnNavigation(sid);
            return View(model);
        }

        [HttpPost("SoilType/{sessionId?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SoilType([FromRoute] string? sessionId, MannerEstimationStep7ViewModel model)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} SoilType() post action called");
            BindSessionIdInViewBeg(sessionId);
            if (model.SoilTypeId == null)
            {
                ModelState.AddModelError("SoilTypeId", Resource.MsgSelectAnOptionBeforeContinuing);
            }

            if (!ModelState.IsValid)
            {
                BindMannerFarmNameAndIdOnNavigation(sessionId);
                model = _mannerEstimationLogic.GetMannerEstimationStep7();
                if (model == null)
                {
                    _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in SoilType() post action");
                    return RedirectToDashboard();
                }
                ViewBag.SoilTypesList = await _mannerLogic.FetchSoilTypesByRB209CountryId(model.FarmRB209CountryId);
                return View(model);
            }

            model = _mannerEstimationLogic.SetMannerEstimationStep7(model);
            if (model == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in SoilType() action");
                return RedirectToDashboard();
            }
            return model.IsCheckAnswer ? RedirectToAction(_updateFieldOrCropDataActionName, new { sid = sessionId }) : RedirectToAction(_cropGroupKey, new { sid = sessionId });
        }
        [HttpGet("CropGroup/{sid?}")]
        public async Task<IActionResult> CropGroup(string? sid, string? q)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} CropGroup() action called");
            if (!string.IsNullOrWhiteSpace(q))
            {
                await BindFarmFieldOrCropDataUpdate(q);
            }
            BindSessionIdInViewBeg(sid);
            MannerEstimationStep8ViewModel? model = _mannerEstimationLogic.GetMannerEstimationStep8();

            if (model == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in CropGroup() action");
                return RedirectToDashboard();
            }
            ViewBag.CropGroupList = await _fieldLogic.FetchCropGroups();
            BindMannerFarmNameAndIdOnNavigation(sid);
            return View(model);
        }

        [HttpPost("CropGroup/{sessionId?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CropGroup([FromRoute] string? sessionId, MannerEstimationStep8ViewModel model)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} CropGroup() post action called");
            BindSessionIdInViewBeg(sessionId);

            if (model.CropGroupId == null)
            {
                ModelState.AddModelError("CropGroupId", Resource.MsgSelectAnOptionBeforeContinuing);
            }

            if (!ModelState.IsValid)
            {
                MannerEstimationStep8ViewModel mannerEstimationStep8View = _mannerEstimationLogic.GetMannerEstimationStep8();
                if (mannerEstimationStep8View == null)
                {
                    _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in CropGroup() action");
                    return RedirectToDashboard();
                }
                mannerEstimationStep8View.CropGroupId = model.CropGroupId;
                ViewBag.CropGroupList = await _fieldLogic.FetchCropGroups();
                BindMannerFarmNameAndIdOnNavigation(sessionId);
                return View(mannerEstimationStep8View);
            }

            model.CropGroupName = await _fieldLogic.FetchCropGroupById(model.CropGroupId ?? 0);
            _mannerEstimationLogic.SetMannerEstimationStep8(model);

            MannerEstimationViewModel? mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession();
            if (mannerEstimationViewModel == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in CropGroup() action");
                return RedirectToDashboard();
            }
            mannerEstimationViewModel.IsSingleCropTypeInList = false;
            _mannerEstimationLogic.SetMannerEstimationToSession(mannerEstimationViewModel);
            return (!string.IsNullOrWhiteSpace(mannerEstimationViewModel.EncryptedMannerEstimationId) && !mannerEstimationViewModel.IsCropGroupChange) ? RedirectToAction(_updateFieldOrCropDataActionName, new { sid = sessionId }) : RedirectToAction("CropType", new { sid = sessionId });
        }

        [HttpGet("CropType/{sid?}")]
        public async Task<IActionResult> CropType(string? sid, string? q)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} CropType() action called");
            if (!string.IsNullOrWhiteSpace(q))
            {
                await BindFarmFieldOrCropDataUpdate(q);
            }
            BindSessionIdInViewBeg(sid);
            MannerEstimationStep9ViewModel? model = _mannerEstimationLogic.GetMannerEstimationStep9();
            if (model == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in CropType() action");
                return RedirectToDashboard();
            }
            List<CropTypeResponse> cropTypeList = await _fieldLogic.FetchCropTypes(model.CropGroupId ?? 0, model.FarmRB209CountryId);
            if (cropTypeList.Count == 1)
            {
                model.CropTypeId = cropTypeList[0].CropTypeId;
                model.CropGroupName = await _fieldLogic.FetchCropGroupById(model.CropGroupId ?? 0);
                model.CropTypeName = await _fieldLogic.FetchCropTypeById(model.CropTypeId ?? 0);
                model = await _mannerEstimationLogic.SetMannerEstimationStep9(model);
                return RedirectIfOneCropType(sid, model);
            }
            ViewBag.CropTypeList = cropTypeList.ToList();
            BindMannerFarmNameAndIdOnNavigation(sid);
            return View(model);
        }


        [HttpPost("CropType/{sessionId?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CropType([FromRoute] string? sessionId, MannerEstimationStep9ViewModel model)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} CropType() post action called");

            BindSessionIdInViewBeg(sessionId);
            if (model.CropTypeId == null)
            {
                ModelState.AddModelError("CropTypeId", Resource.MsgSelectAnOptionBeforeContinuing);
            }

            if (!ModelState.IsValid)
            {
                BindMannerFarmNameAndIdOnNavigation(sessionId);
                model = _mannerEstimationLogic.GetMannerEstimationStep9();
                if (model == null)
                {
                    _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in CropType() action");
                    return RedirectToDashboard();
                }
                ViewBag.CropTypeList = await _fieldLogic.FetchCropTypes(model.CropGroupId ?? 0, model.FarmRB209CountryId);
                return View(model);
            }

            model.CropGroupName = await _fieldLogic.FetchCropGroupById(model.CropGroupId ?? 0);
            model.CropTypeName = await _fieldLogic.FetchCropTypeById(model.CropTypeId ?? 0);
            model = await _mannerEstimationLogic.SetMannerEstimationStep9(model);
            if (model == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in CropType() action");
                return RedirectToDashboard();
            }
            MannerEstimationViewModel? mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession();
            if (mannerEstimationViewModel == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in CropType() action");
                return RedirectToDashboard();
            }
            if (model.CropTypeId != null && Enum.IsDefined(typeof(NMP.Commons.Enums.EarlyOrLateSownCropTypes), model.CropTypeId))
            {
                return RedirectToAction(_sowingDate, new { sid = sessionId });
            }
            if (!string.IsNullOrWhiteSpace(mannerEstimationViewModel.EncryptedSoilOrCropTypeChangeCounter))
            {
                return RedirectToAction(_applicationDateKey, new { sid = sessionId });
            }

            return (!string.IsNullOrWhiteSpace(mannerEstimationViewModel.EncryptedMannerEstimationId)) ? RedirectToAction(_updateFieldOrCropDataActionName, new { sid = sessionId }) : RedirectToAction(_manureGroupKey, new { sid = sessionId });
        }
        private IActionResult RedirectIfOneCropType(string? sid, MannerEstimationStep9ViewModel? model)
        {
            if (model == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in CropType() action");
                return RedirectToDashboard();
            }
            MannerEstimationViewModel? mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession();
            if (mannerEstimationViewModel == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in CropType() action");
                return RedirectToDashboard();
            }
            mannerEstimationViewModel.IsSingleCropTypeInList = true;
            _mannerEstimationLogic.SetMannerEstimationToSession(mannerEstimationViewModel);
            if (model.CropTypeId != null && Enum.IsDefined(typeof(NMP.Commons.Enums.EarlyOrLateSownCropTypes), model.CropTypeId))
            {
                return RedirectToAction(_sowingDate, new { sid = sid });
            }
            if (!string.IsNullOrWhiteSpace(mannerEstimationViewModel.EncryptedSoilOrCropTypeChangeCounter))
            {
                return RedirectToAction(_applicationDateKey, new { sid = sid });
            }

            return (!string.IsNullOrWhiteSpace(mannerEstimationViewModel.EncryptedMannerEstimationId)) ? RedirectToAction(_updateFieldOrCropDataActionName, new { sid = sid }) : RedirectToAction(_manureGroupKey, new { sid = sid });
        }

        [HttpGet("IsEarlySown")]
        public IActionResult IsEarlySown()
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} IsEarlySown() action called");

            MannerEstimationStep10ViewModel? model = _mannerEstimationLogic.GetMannerEstimationStep10();
            if (model == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in IsEarlySown() action");
                return RedirectToDashboard();
            }
            return View(model);
        }

        [HttpPost("IsEarlySown")]
        [ValidateAntiForgeryToken]
        public IActionResult IsEarlySown(MannerEstimationStep10ViewModel model)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} IsEarlySown() post action called");


            if (model.IsEarlySown == null)
            {
                ModelState.AddModelError("IsEarlySown", Resource.MsgSelectAnOptionBeforeContinuing);
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            model = _mannerEstimationLogic.SetMannerEstimationStep10(model);

            return model.IsCheckAnswer ? RedirectToAction(_updateFieldOrCropDataActionName) : RedirectToAction(_manureGroupKey);
        }
        [HttpGet("ManureGroup/{sid?}")]
        public async Task<IActionResult> ManureGroup(string? sid, string? q, string? r, string? s)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} ManureGroup() action called");
            if (!string.IsNullOrWhiteSpace(q))
            {
                await BindApplicationDetailForUpdate(q);
            }
            BindSessionIdInViewBeg(sid);
            MannerEstimationStep11ViewModel? model = _mannerEstimationLogic.GetMannerEstimationStep11();
            if (model == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in ManureGroup() action");
                return RedirectToDashboard();
            }

            (List<SelectListItem> manureGroupList, Error? error) = await FetchManureGroup();
            if (error == null)
            {
                ViewBag.ManureGroupList = manureGroupList;
            }

            if (!string.IsNullOrWhiteSpace(r) && !string.IsNullOrWhiteSpace(s))
            {
                model.EncryptedMannerEstimationId = r;
                model.IsComingForAddNewApplication = true;
                MannerEstimationViewModel? mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession();
                if (mannerEstimationViewModel != null)
                {
                    mannerEstimationViewModel.EncryptedMannerEstimationId = r;
                    mannerEstimationViewModel.IsComingForAddNewApplication = true;
                    _mannerEstimationLogic.SetMannerEstimationToSession(mannerEstimationViewModel);
                }
                (MannerEstimation? estimate, error) = await _mannerEstimationLogic.FetchMannerEstimateById(Convert.ToInt32(_mannerEstimationProtector.Unprotect(r)));
                if (error == null && estimate != null)
                {
                    (MannerFarmViewModel? mannerFarm, error) = await _mannerEstimationLogic.FetchMannerFarmById(estimate.MannerFarmID.Value);
                    if (error == null && mannerFarm != null)
                    {
                        model.CountryId = mannerFarm.CountryID ?? 0;
                        model.CropTypeId = estimate.CropTypeID ?? 0;
                        model.IsFarmOrganic = mannerFarm.RegisteredOrganicProducer;
                        model.IsWithinNVZ = estimate.IsWithinNVZ;
                    }
                }



                await _mannerEstimationLogic.SetMannerEstimationStep11(model);
            }
            BindMannerFarmNameAndIdOnNavigation(sid);
            return View(model);
        }

        [HttpPost("ManureGroup/{sessionId?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ManureGroup([FromRoute] string? sessionId, MannerEstimationStep11ViewModel model)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} ManureGroup() post action called");
            BindSessionIdInViewBeg(sessionId);

            if (model.ManureGroupId == null)
            {
                ModelState.AddModelError("ManureGroupId", Resource.MsgSelectAnOptionBeforeContinuing);
            }
            Error? error = null;
            BindMannerFarmNameAndIdOnNavigation(sessionId);
            if (!ModelState.IsValid)
            {
                model = _mannerEstimationLogic.GetMannerEstimationStep11();
                if (model == null)
                {
                    _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in ManureGroup() action");
                    return RedirectToDashboard();
                }
                (List<SelectListItem> manureGroupList, error) = await FetchManureGroup();
                if (error == null)
                {
                    ViewBag.ManureGroupList = manureGroupList;
                }
                return View(model);
            }

            if (model.ManureGroupId.HasValue)
            {
                (CommonResponse manureGroup, error) = await _mannerLogic.FetchManureGroupById(model.ManureGroupId.Value);
                if (error == null && manureGroup != null)
                {
                    model.ManureGroupName = manureGroup.Name;
                }
            }

            await _mannerEstimationLogic.SetMannerEstimationStep11(model);

            return RedirectToAction("ManureType", new { sid = sessionId });
        }
        private async Task<(List<SelectListItem>, Error?)> FetchManureGroup()
        {
            List<SelectListItem> selectListItems = new List<SelectListItem>();
            (List<CommonResponse> manureGroupList, Error? error) = await _mannerLogic.FetchManureGroupList();
            if (error == null && manureGroupList.Count > 0)
            {
                selectListItems = manureGroupList.OrderBy(x => x.SortOrder).Select(f => new SelectListItem
                {
                    Value = f.Id.ToString(),
                    Text = f.Name.ToString()
                }).ToList();

            }
            return (selectListItems, error);
        }

        private async Task<(List<SelectListItem>, Error?)> FetchManureType(MannerEstimationStep12ViewModel model)
        {
            List<SelectListItem> selectListItems = new List<SelectListItem>();
            (List<ManureType> manureTypeList, Error? error) = await _mannerLogic.FetchManureTypeList(model.ManureGroupId, model.FarmRB209CountryId);
            if (error == null && manureTypeList.Count > 0)
            {
                selectListItems = manureTypeList.OrderBy(m => m.SortOrder).Select(f => new SelectListItem
                {
                    Value = f.Id.ToString(),
                    Text = f.Name
                }).ToList();
            }
            return (selectListItems, error);
        }
        [HttpGet("ManureType/{sid?}")]
        public async Task<IActionResult> ManureType(string? sid, string? q)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} ManureType() action called");
            if (!string.IsNullOrWhiteSpace(q))
            {
                await BindApplicationDetailForUpdate(q);
            }
            BindSessionIdInViewBeg(sid);
            MannerEstimationStep12ViewModel? model = _mannerEstimationLogic.GetMannerEstimationStep12();
            if (model == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in ManureType() action");
                return RedirectToDashboard();
            }
            (List<SelectListItem> manureTypeList, Error? error) = await FetchManureType(model);
            if (error == null)
            {
                ViewBag.ManureTypeList = manureTypeList;
            }
            BindMannerFarmNameAndIdOnNavigation(sid);
            return View(model);
        }

        [HttpPost("ManureType/{sessionId?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ManureType([FromRoute] string? sessionId, MannerEstimationStep12ViewModel model)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} ManureType() post action called");
            BindSessionIdInViewBeg(sessionId);

            if (model.ManureTypeId == null)
            {
                ModelState.AddModelError("ManureTypeId", Resource.MsgSelectAnOptionBeforeContinuing);
            }
            Error? error = null;
            BindMannerFarmNameAndIdOnNavigation(sessionId);
            if (!ModelState.IsValid)
            {
                model = _mannerEstimationLogic.GetMannerEstimationStep12();
                if (model == null)
                {
                    _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in ManureType() action");
                    return RedirectToDashboard();
                }
                (List<SelectListItem> manureTypeList, error) = await FetchManureType(model);
                if (error == null)
                {
                    ViewBag.ManureTypeList = manureTypeList;
                }
                return View(model);
            }

            if (model.ManureTypeId.HasValue)
            {
                (ManureType? manureType, error) = await _mannerLogic.FetchManureTypeByManureTypeId(model.ManureTypeId ?? 0);
                if (error == null && manureType != null && !string.IsNullOrWhiteSpace(manureType.Name))
                {
                    model.ManureTypeName = manureType.Name;
                }
            }
            model = _mannerEstimationLogic.SetMannerEstimationStep12(model);
            if (model == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in ManureGroup() action");
                return RedirectToDashboard();
            }
            MannerEstimationViewModel? mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession();
            return (!string.IsNullOrWhiteSpace(mannerEstimationViewModel?.EncryptedMannerEstimationId) && !model.IsManureTypeChange && !model.IsComingForAddNewApplication) ? RedirectToAction(_updateApplicationDataActionName, new { sid = sessionId }) : RedirectToAction(_applicationDateKey, new { sid = sessionId });
        }
        public static (DateTime StartDate, DateTime EndDate) GetHarvestYear(DateTime date)
        {
            if (date.Month >= 8) // August to December
            {
                return (
                    new DateTime(date.Year, 8, 1, 0, 0, 0, DateTimeKind.Utc),
                    new DateTime(date.Year + 1, 7, 31, 0, 0, 0, DateTimeKind.Utc)
                );
            }
            else // January to July
            {
                return (
                    new DateTime(date.Year - 1, 8, 1, 0, 0, 0, DateTimeKind.Utc),
                    new DateTime(date.Year, 7, 31, 0, 0, 0, DateTimeKind.Utc)
                );
            }
        }

        public static (bool, int?, int?) ValidateApplicationDate(DateTime applicationDate, DateTime? sowingDate, DateTime? otherApplication)
        {
            // If sowing date or other application date is available, application date must be in the same harvest year
            if (sowingDate.HasValue)
            {
                var harvestYear = GetHarvestYear(sowingDate.Value);
                return (applicationDate >= harvestYear.StartDate &&
                       applicationDate <= harvestYear.EndDate, harvestYear.StartDate.Year, harvestYear.EndDate.Year);
            }
            if (otherApplication.HasValue)
            {
                var harvestYear = GetHarvestYear(otherApplication.Value);

                return (applicationDate >= harvestYear.StartDate &&
                       applicationDate <= harvestYear.EndDate, harvestYear.StartDate.Year, harvestYear.EndDate.Year);
            }

            return (true, null, null);
        }
        [HttpGet("ApplicationDate/{sid?}")]
        public async Task<IActionResult> ApplicationDate(string? sid, string? q)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} ApplicationDate() action called");
            if (!string.IsNullOrWhiteSpace(q))
            {
                await BindApplicationDetailForUpdate(q);
            }
            BindSessionIdInViewBeg(sid);
            MannerEstimationStep13ViewModel? model = _mannerEstimationLogic.GetMannerEstimationStep13();
            if (model == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in SoilType() action");
                return RedirectToDashboard();
            }
            MannerEstimationViewModel mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession();

            if (mannerEstimationViewModel != null && !string.IsNullOrWhiteSpace(mannerEstimationViewModel.EncryptedMannerEstimationId))
            {
                if (string.IsNullOrWhiteSpace(mannerEstimationViewModel.EncryptedSoilOrCropTypeChangeCounter))
                {
                    await BindFarmFieldOrCropDataUpdate(mannerEstimationViewModel.EncryptedMannerEstimationId, sid);
                }
                model = _mannerEstimationLogic.GetMannerEstimationStep13();

            }

            var (manureType, error) = await _mannerLogic.FetchManureTypeByManureTypeId(model.ManureTypeId ?? 0);
            if (manureType?.HighReadilyAvailableNitrogen == true && model.IsWithinNVZ == true)
            {
                bool isPerennial = await _cropLogic.FetchIsPerennialByCropTypeId(model.CropTypeId ?? 0);
                int fieldType = model.CropGroupId == (int)NMP.Commons.Enums.CropGroup.Grass ? (int)NMP.Commons.Enums.FieldType.Grass : (int)NMP.Commons.Enums.FieldType.Arable;

                bool isSandyShallowSoil = _mannerEstimationLogic.CheckSandyShallowByTopSoilSubSoilId(model.TopSoilId ?? 0, model.SubSoilId ?? 0, model.CountryId);
                if (string.IsNullOrEmpty(error?.Message))
                {
                    string closedPeriod = Functions.GetMannerClosedPeriod(isSandyShallowSoil, fieldType, model.SowingDate, model.CountryId, model.CropGroupId ?? 0, model.CropTypeId ?? 0, isPerennial);
                    model.ClosedPeriod = closedPeriod;
                }

            }
            model.IsWarningMsgNeedToShow = false;
            model.IsClosedPeriodWarning = false;
            model.IsApplicationJulyToSeptWarning = false;
            model.IsEndClosedPeriodFebruaryExistWithinThreeWeeks = false;

            model = _mannerEstimationLogic.SetMannerEstimationStep13(model);
            BindMannerFarmNameAndIdOnNavigation(sid);
            return View(model);
        }


        [HttpPost("ApplicationDate/{sessionId?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApplicationDate([FromRoute] string? sessionId, MannerEstimationStep13ViewModel formData)
        {
            _logger.LogTrace($"Manner Estimation Controller : ApplicationDate() post action called");
            MannerEstimationStep13ViewModel? model = null;
            try
            {
                AddErrorIfNull(formData.ApplicationDate, _applicationDateKey, Resource.MsgEnterADateBeforeContinuing);
                ValidationForDate(_applicationDateKey);

                await ValidateApplicationDate(formData);

                BindMannerFarmNameAndIdOnNavigation(sessionId);
                BindSessionIdInViewBeg(sessionId);
                model = _mannerEstimationLogic.GetMannerEstimationStep13();
                if (model == null)
                {
                    _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in ApplicationDate() action");
                    return RedirectToDashboard();
                }
                if (!ModelState.IsValid)
                {
                    model.ApplicationDate = formData.ApplicationDate;
                    return View(model);
                }
                CheckClosedPeriodWarningForManureApplyingDate(model);
                model.ApplicationDate = formData.ApplicationDate;
                var (manureType, error) = await _mannerLogic.FetchManureTypeByManureTypeId(model.ManureTypeId ?? 0);
                model = _mannerEstimationLogic.SetMannerEstimationStep13(model);
                //non organic farm, high N, NVZ
                bool flowControl = true; IActionResult? value = null;
                if ((!string.IsNullOrWhiteSpace(model.ClosedPeriod) || model.CountryId == (int)NMP.Commons.Enums.FarmCountry.Scotland) && string.IsNullOrWhiteSpace(error?.Message))
                {
                    int harvestYear = GetHarvestYearFromApplicationDate(model.ApplicationDate ?? DateTime.SpecifyKind(DateTime.MinValue, DateTimeKind.Utc));

                    error = await CheckApplicationDateWarnings(model, manureType, harvestYear, true);
                    if (!string.IsNullOrWhiteSpace(error?.Message))
                    {
                        TempData["ApplicationDateError"] = error.Message;
                    }

                    (flowControl, value) = BindPropertiesForManureApplyingDate(model);
                    if (!flowControl && value != null)
                    {
                        return value;
                    }
                }
                MannerEstimationViewModel? mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession();

                (flowControl, value) = RedirectForApplicationDate(sessionId, model, mannerEstimationViewModel);
                if (!flowControl && value != null)
                {
                    return value;
                }

                return (!string.IsNullOrWhiteSpace(mannerEstimationViewModel?.EncryptedMannerEstimationId) && !mannerEstimationViewModel.IsComingForAddNewApplication && !model.IsManureTypeChange) ? RedirectToAction(_updateApplicationDataActionName, new { sid = sessionId }) : RedirectToAction("ApplicationMethod", new { sid = sessionId });
            }
            catch (Exception ex)
            {
                _logger.LogTrace(ex, "Manner Estimation Controller  : Exception in ApplicationDate() post action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
                ViewBag.Error = ex.Message;
                return View(model);
            }

        }

        private (bool flowControl, IActionResult? value) RedirectForApplicationDate(string sessionId, MannerEstimationStep13ViewModel model, MannerEstimationViewModel? mannerEstimationViewModel)
        {
            if (mannerEstimationViewModel != null && !string.IsNullOrWhiteSpace(mannerEstimationViewModel.EncryptedSoilOrCropTypeChangeCounter))
            {
                if (mannerEstimationViewModel.MannerEstimationStep13.IsCropTypeChange && mannerEstimationViewModel.MannerEstimationStep9.ArableGrassConversion)
                {
                    return (flowControl: false, value: RedirectToAction("ApplicationMethod", new { sid = sessionId }));
                }
                return (flowControl: false, value: RedirectToAction(_applicationRateMethodAction, new { sid = sessionId }));
            }

            if (!string.IsNullOrWhiteSpace(mannerEstimationViewModel?.EncryptedMannerEstimationId) && !model.IsManureTypeChange && model.IsApplicationDateChange && !mannerEstimationViewModel.IsComingForAddNewApplication)
            {
                return (flowControl: false, value: RedirectToAction(_conditionsAffectingNutrients, new { sid = sessionId }));
            }

            return (flowControl: true, value: null);
        }

        private void CheckClosedPeriodWarningForManureApplyingDate(MannerEstimationStep13ViewModel model)
        {
            MannerEstimationStep13ViewModel? manureViewModel = _mannerEstimationLogic.GetMannerEstimationStep13();
            if (manureViewModel != null && model.ApplicationDate != manureViewModel.ApplicationDate)
            {
                model.IsWarningMsgNeedToShow = false;
                model.IsApplicationDateChange = true;
            }

            model.IsClosedPeriodWarning = false;
            model.IsApplicationJulyToSeptWarning = false;
            model.IsEndClosedPeriodFebruaryExistWithinThreeWeeks = false;
        }

        private async Task ValidateApplicationDate(MannerEstimationStep13ViewModel formData)
        {
            MannerEstimationStep13ViewModel? mannerEstimationStep13View = _mannerEstimationLogic.GetMannerEstimationStep13();
            if (mannerEstimationStep13View == null)
            {
                return;
            }

            if (formData.ApplicationDate != null)
            {
                if (mannerEstimationStep13View.SowingDate != null)
                {
                    var (isValid, startDate, endDate) = ValidateApplicationDate(formData.ApplicationDate.Value, mannerEstimationStep13View.SowingDate, null);
                    if (!isValid)
                    {
                        ModelState.AddModelError(_applicationDateKey, string.Format(Resource.MsgApplicationDateHarvestYearValidation, startDate, endDate));
                    }
                }
                else if (!string.IsNullOrWhiteSpace(mannerEstimationStep13View.EncryptedMannerEstimateId))
                {
                    int mannerEstimationId = Convert.ToInt32(_mannerEstimationProtector.Unprotect(mannerEstimationStep13View.EncryptedMannerEstimateId));
                    (MannerEstimationResultResponse? mannerEstimationResultResponse, _) = await _mannerEstimationLogic.FetchMannerApplicationResultById(mannerEstimationId);
                    if (mannerEstimationResultResponse?.MannerEstimationApplication.Count >= 1)
                    {
                        var (isValid, startDate, endDate) = ValidateApplicationDate(formData.ApplicationDate.Value, null, mannerEstimationResultResponse.MannerEstimationApplication[0]?.ApplicationDate);
                        if (!isValid)
                        {
                            ModelState.AddModelError(_applicationDateKey, string.Format(Resource.MsgApplicationDateHarvestYearValidation, startDate, endDate));

                        }
                    }
                }
            }
        }

        private async Task<Error?> CheckApplicationDateWarnings(
    MannerEstimationStep13ViewModel model,
    ManureType? manureType,
    int harvestYear,
    bool persistToSession = true)
        {
            Error? error = null;
            DateTime endDate = DateTime.SpecifyKind(DateTime.MinValue, DateTimeKind.Utc);
            DateTime startDate = DateTime.SpecifyKind(DateTime.MinValue, DateTimeKind.Utc);
            GetStartEndDates(model, ref endDate, ref startDate);

            if (model.CountryId != (int)NMP.Commons.Enums.FarmCountry.Scotland)
            {
                if (!(model.IsFarmOrganic ?? false) && manureType.HighReadilyAvailableNitrogen.GetValueOrDefault() && (model.IsWithinNVZ ?? false))
                {
                    await HandleNonOrganicHighNWarning(startDate, endDate, model);
                }
                if ((model.IsFarmOrganic ?? false) && manureType.HighReadilyAvailableNitrogen.GetValueOrDefault() && (model.IsWithinNVZ ?? false))
                {
                    await HandleOrganicHighNWarning(startDate, endDate, model);
                }
            }

            await CheckScotlandClosedPeriodWarning(model, manureType, endDate, startDate);

            // England-specific warning for Winter Oilseed Rape or Grass
            await EndOctoberToEndClosedPeriodWarning(endDate, model, harvestYear);

            error = await EndClosedPeriodEndFebSlurryPoultryTwentyDayWarning(model);
            if (!string.IsNullOrWhiteSpace(error?.Message))
            {
                return error;
            }

            if (model.CountryId == (int)NMP.Commons.Enums.FarmCountry.Scotland)
            {
                //01 July to 30 September scotland warning
                await HandleScotlandHighN(model, harvestYear);

                //There have been 20 days or less since the last application livestock manure
                if (IsLivestockCondition(model))
                {
                    error = await HandleLivestockManureRule(model);
                    if (!string.IsNullOrWhiteSpace(error?.Message))
                    {
                        return error;
                    }
                }
            }

            if (persistToSession)
            {
                _mannerEstimationLogic.SetMannerEstimationStep13(model);
            }

            return error;
        }

        private static void GetStartEndDates(MannerEstimationStep13ViewModel model, ref DateTime endDate, ref DateTime startDate)
        {
            if (model.ClosedPeriod != null && model.ApplicationDate != null)
            {
                (startDate, endDate) = GetClosedPeriodDates(model.ClosedPeriod, model.ApplicationDate.Value);
            }
        }

        private async Task CheckScotlandClosedPeriodWarning(MannerEstimationStep13ViewModel model, ManureType? manureType, DateTime endDate, DateTime startDate)
        {
            if (model.CountryId == (int)NMP.Commons.Enums.FarmCountry.Scotland && manureType.HighReadilyAvailableNitrogen.GetValueOrDefault() && (model.IsWithinNVZ ?? false))
            {
                await HandleNonOrganicHighNWarning(startDate, endDate, model);
            }
        }

        private async Task<Error?> EndClosedPeriodEndFebSlurryPoultryTwentyDayWarning(MannerEstimationStep13ViewModel model)
        {
            Error? error = null;
            int? mannerEstimationId = model.MannerEstimationId;
            if (model.MannerEstimationId == null && !string.IsNullOrWhiteSpace(model.EncryptedMannerEstimateId))
            {
                mannerEstimationId = Convert.ToInt32(_mannerEstimationProtector.Unprotect(model.EncryptedMannerEstimateId));
            }
            bool? isWithinClosedPeriodAndFebruary = WarningWithinPeriod.CheckEndClosedPeriodAndFebruary(model.ApplicationDate.Value, model.ClosedPeriod);
            if (isWithinClosedPeriodAndFebruary == true)
            {
                int currentApplicationId = 0;
                if (!string.IsNullOrWhiteSpace(model.EncryptedMannerApplicationsId))
                {
                    currentApplicationId = Convert.ToInt32(_mannerEstimationProtector.Unprotect(model.EncryptedMannerApplicationsId));
                }
                (List<MannerEstimationApplication> mannerApplications, error) = await _mannerEstimationLogic.FetchMannerApplicationsByMannerEstimationId(mannerEstimationId ?? 0);
                mannerApplications = mannerApplications.Where(x => x.ID != currentApplicationId).ToList();
                if (mannerApplications.Count > 0)
                {
                    MannerEstimationApplication? mannerApplicationWithin21Days = GetApplicationWithinThreeWeeks(model, mannerApplications);
                    if (mannerApplicationWithin21Days != null)
                    {
                        bool isSlurryPrevApp = CommonHelpers.IsSlurryType(mannerApplicationWithin21Days.ManureTypeID);
                        bool isPoultryManurePrevApp = mannerApplicationWithin21Days.ManureTypeID == (int)NMP.Commons.Enums.ManureTypes.PoultryManure;
                        bool isSlurryCurrentApp = CommonHelpers.IsSlurryType(model.ManureTypeId);
                        bool isPoultryManureCurrentApp = model.ManureTypeId == (int)NMP.Commons.Enums.ManureTypes.PoultryManure;

                        if (CheckIsSlurryOrPoultry(isSlurryPrevApp, isPoultryManurePrevApp, isSlurryCurrentApp, isPoultryManureCurrentApp))
                        {
                            // warning excel sheet row no. 21
                            model.IsEndClosedPeriodFebruaryExistWithinThreeWeeks = true;

                            WarningResponse warning =
                                await _warningLogic.FetchWarningByCountryIdAndWarningKeyAsync(
                                    model.CountryId,
                                    NMP.Commons.Enums.WarningKey
                                        .AllowWeeksBetweenSlurryPoultryApplications.ToString());

                            model.EndClosedPeriodFebruaryExistWithinThreeWeeksHeader = warning.Header;
                            model.EndClosedPeriodFebruaryExistWithinThreeWeeksCodeID = warning.WarningCodeID;
                            model.EndClosedPeriodFebruaryExistWithinThreeWeeksLevelID = warning.WarningLevelID;
                            model.EndClosedPeriodFebruaryExistWithinThreeWeeksPara1 = warning.Para1;
                            model.EndClosedPeriodFebruaryExistWithinThreeWeeksPara2 = warning.Para2;
                            model.EndClosedPeriodFebruaryExistWithinThreeWeeksPara3 = warning.Para3;
                        }
                    }

                }

            }
            return error;

        }

        private static bool CheckIsSlurryOrPoultry(bool isSlurryPrevApp, bool isPoultryManurePrevApp, bool isSlurryCurrentApp, bool isPoultryManureCurrentApp)
        {
            return (isSlurryPrevApp || isPoultryManurePrevApp) && (isSlurryCurrentApp || isPoultryManureCurrentApp);
        }

        private static MannerEstimationApplication? GetApplicationWithinThreeWeeks(MannerEstimationStep13ViewModel model, List<MannerEstimationApplication> mannerApplications)
        {
            return mannerApplications.FirstOrDefault(x =>
            (model.ApplicationDate.Value - x.ApplicationDate).TotalDays >= 0 &&
            (model.ApplicationDate.Value - x.ApplicationDate).TotalDays <= 21);
        }

        private async Task<Error?> HandleLivestockManureRule(MannerEstimationStep13ViewModel model)
        {
            int? mannerEstimationId = model.MannerEstimationId;
            if (model.MannerEstimationId == null && !string.IsNullOrWhiteSpace(model.EncryptedMannerEstimateId))
            {
                mannerEstimationId = Convert.ToInt32(_mannerEstimationProtector.Unprotect(model.EncryptedMannerEstimateId));
            }

            int currentApplicationId = 0;
            if (!string.IsNullOrWhiteSpace(model.EncryptedMannerApplicationsId))
            {
                currentApplicationId = Convert.ToInt32(_mannerEstimationProtector.Unprotect(model.EncryptedMannerApplicationsId));
            }

            (List<MannerEstimationApplication> mannerApplications, Error? error) = await _mannerEstimationLogic.FetchMannerApplicationsByMannerEstimationId(mannerEstimationId ?? 0);
            mannerApplications = mannerApplications.Where(x => x.ID != currentApplicationId).ToList();
            if (mannerApplications.Count > 0 && model.ApplicationDate != null)
            {
                var mannerApplicationWithin21Days = mannerApplications.FirstOrDefault(x =>
                (model.ApplicationDate.Value - x.ApplicationDate).TotalDays >= 0 &&
                (model.ApplicationDate.Value - x.ApplicationDate).TotalDays <= 21);
                if (mannerApplicationWithin21Days != null)
                {
                    (ManureType? manureType, error) = await _mannerLogic.FetchManureTypeByManureTypeId(mannerApplicationWithin21Days.ManureTypeID ?? 0);
                    if (manureType != null && manureType.ManureGroupId == (int)NMP.Commons.Enums.ManureGroup.LivestockManure)
                    {
                        await ApplyLivestockWarning(model);
                    }
                }
            }
            return error;
        }
        private async Task HandleScotlandHighN(MannerEstimationStep13ViewModel model, int harvestYear)
        {

            if (model.CropTypeId != (int)NMP.Commons.Enums.CropTypes.Grass)
            {
                if (IsWithinRange(harvestYear, model.ApplicationDate.Value, 7, 1, 7, 31) && (model.SowingDate == null || (model.SowingDate.Value - model.ApplicationDate.Value).TotalDays >= 43))
                {
                    await ScotlandJulyHighNWarning(model);
                }

                if (IsWithinRange(harvestYear - 1, model.ApplicationDate.Value, 8, 1, 9, 30) &&
                    (model.SowingDate == null || (model.SowingDate.Value - model.ApplicationDate.Value).TotalDays >= 43))
                {
                    await ScotlandJulyHighNWarning(model);
                }
            }

        }
        private async Task<(MannerEstimationStep13ViewModel, Error?)> ScotlandJulyHighNWarning(MannerEstimationStep13ViewModel model)
        {
            //scotland warning excel sheet row no. 26
            WarningResponse warning = await _warningLogic.FetchWarningByCountryIdAndWarningKeyAsync(
                model.CountryId, NMP.Commons.Enums.WarningKey.RanManureJulyToSep.ToString());
            model.ApplicationJulyToSeptHeader = warning.Header;
            model.ApplicationJulyToSeptCodeID = warning.WarningCodeID;
            model.ApplicationJulyToSeptLevelID = warning.WarningLevelID;
            model.ApplicationJulyToSeptPara1 = warning.Para1;
            model.ApplicationJulyToSeptPara2 = warning.Para2;
            model.ApplicationJulyToSeptPara3 = warning.Para3;
            model.IsApplicationJulyToSeptWarning = true;

            return (model, null);
        }
        private static bool IsWithinRange(int harvestYear, DateTime applicationDate, int startMonth, int startDay, int endMonth, int endDay)
        {

            DateTime start = new DateTime(harvestYear, startMonth, startDay, 0, 0, 0, DateTimeKind.Utc);

            DateTime end = new DateTime(harvestYear, endMonth, endDay, 0, 0, 0, DateTimeKind.Utc);

            return WarningWithinPeriod.IsApplicationDateWithinDateRange(applicationDate, start, end);
        }

        private async Task ApplyLivestockWarning(MannerEstimationStep13ViewModel model)
        {
            model.IsEndClosedPeriodFebruaryExistWithinThreeWeeks = true;

            var warning =
                await _warningLogic.FetchWarningByCountryIdAndWarningKeyAsync(
                    model.CountryId,
                    NMP.Commons.Enums.WarningKey
                        .AllowWeeksBetweenSlurryPoultryApplications.ToString());

            model.EndClosedPeriodFebruaryExistWithinThreeWeeksHeader = warning.Header;
            model.EndClosedPeriodFebruaryExistWithinThreeWeeksCodeID = warning.WarningCodeID;
            model.EndClosedPeriodFebruaryExistWithinThreeWeeksLevelID = warning.WarningLevelID;
            model.EndClosedPeriodFebruaryExistWithinThreeWeeksPara1 = warning.Para1;
            model.EndClosedPeriodFebruaryExistWithinThreeWeeksPara2 = warning.Para2;
            model.EndClosedPeriodFebruaryExistWithinThreeWeeksPara3 = warning.Para3;
        }

        private (bool flowControl, IActionResult? value) BindPropertiesForManureApplyingDate(MannerEstimationStep13ViewModel model)
        {
            if (model.IsClosedPeriodWarning || model.IsEndClosedPeriodFebruaryExistWithinThreeWeeks || model.IsApplicationJulyToSeptWarning)
            {
                if (!model.IsWarningMsgNeedToShow)
                {
                    model.IsWarningMsgNeedToShow = true;
                    model = _mannerEstimationLogic.SetMannerEstimationStep13(model);
                    return (flowControl: false, value: View(model));
                }
            }
            else
            {
                model.IsWarningMsgNeedToShow = false;
                model.IsClosedPeriodWarning = false;
                model.IsApplicationJulyToSeptWarning = false;
                model.IsEndClosedPeriodFebruaryExistWithinThreeWeeks = false;
            }
            _mannerEstimationLogic.SetMannerEstimationStep13(model);
            return (flowControl: true, value: null);
        }
        private static bool IsLivestockCondition(MannerEstimationStep13ViewModel model)
        {
            return (model.ManureGroupId ==
                       (int)NMP.Commons.Enums.ManureGroup.LivestockManure) &&
                   model.IsWithinNVZ.Value;
        }
        private static int GetHarvestYearFromApplicationDate(DateTime applicationDate)
        {
            return applicationDate.Month >= 8
                ? applicationDate.Year + 1
                : applicationDate.Year;
        }
        private static (DateTime StartDate, DateTime EndDate) GetClosedPeriodDates(string closedPeriod, DateTime applicationDate)
        {
            int harvestYear = GetHarvestYearFromApplicationDate(applicationDate);

            string[] parts = closedPeriod.Split(" to ");

            string startPart = parts[0]; // e.g. "1 October"
            string endPart = parts[1];   // e.g. "31 January"

            var startTokens = startPart.Split(' ');
            var endTokens = endPart.Split(' ');

            int startDay = int.Parse(startTokens[0]);
            int startMonth = DateTime.ParseExact(
                startTokens[1],
                "MMMM",
                CultureInfo.InvariantCulture).Month;

            int endDay = int.Parse(endTokens[0]);
            int endMonth = DateTime.ParseExact(
                endTokens[1],
                "MMMM",
                CultureInfo.InvariantCulture).Month;

            int startYear = startMonth >= 8 ? harvestYear - 1 : harvestYear;

            int endYear = endMonth >= 8 ? harvestYear - 1 : harvestYear;

            DateTime startDate = new(startYear, startMonth, startDay, 00, 00, 00, DateTimeKind.Unspecified);
            DateTime endDate = new(endYear, endMonth, endDay, 00, 00, 00, DateTimeKind.Unspecified);

            return (startDate, endDate);
        }
        private async Task HandleNonOrganicHighNWarning(DateTime startDate, DateTime endDate, MannerEstimationStep13ViewModel model)
        {
            bool isWithinClosedPeriod = WarningWithinPeriod.IsApplicationDateWithinDateRange(
                model.ApplicationDate, startDate, endDate);

            if (isWithinClosedPeriod)
            {
                //warning excel sheet row no. 10
                WarningResponse warning = await _warningLogic.FetchWarningByCountryIdAndWarningKeyAsync(
                    model.CountryId, NMP.Commons.Enums.WarningKey.HighNOrganicManureClosedPeriod.ToString());
                model.ClosedPeriodWarningHeader = warning.Header;
                model.ClosedPeriodWarningCodeID = warning.WarningCodeID;
                model.ClosedPeriodWarningLevelID = warning.WarningLevelID;
                model.ClosedPeriodWarningPara1 = warning.Para1;
                model.ClosedPeriodWarningPara2 = warning.Para2;
                model.ClosedPeriodWarningPara3 = warning.Para3;
                model.IsClosedPeriodWarning = true;
            }
        }

        private async Task HandleOrganicHighNWarning(DateTime startDate, DateTime endDate,
            MannerEstimationStep13ViewModel model)
        {
            bool isWithinClosedPeriod = false;

            isWithinClosedPeriod = WarningWithinPeriod.IsApplicationDateWithinDateRange(model.ApplicationDate, startDate, endDate);
            HashSet<int> cropTypeIdsForTrigger = WarningWithinPeriod.FilteredCropForWarning();
            if (isWithinClosedPeriod && !cropTypeIdsForTrigger.Contains(model.CropTypeId ?? 0))
            {
                //warning excel sheet row no. 12
                model.IsClosedPeriodWarning = true;
                WarningResponse warning = await _warningLogic.FetchWarningByCountryIdAndWarningKeyAsync(
                    model.CountryId, NMP.Commons.Enums.WarningKey.HighNOrganicManureClosedPeriodOrganicFarm.ToString());
                model.ClosedPeriodWarningHeader = warning.Header;
                model.ClosedPeriodWarningCodeID = warning.WarningCodeID;
                model.ClosedPeriodWarningLevelID = warning.WarningLevelID;
                model.ClosedPeriodWarningPara1 = warning.Para1;
                model.ClosedPeriodWarningPara3 = warning.Para3;
            }



        }

        private async Task EndOctoberToEndClosedPeriodWarning(DateTime endDate, MannerEstimationStep13ViewModel model, int harvestYear)
        {
            DateTime endOfOctober = new DateTime(harvestYear - 1, 10, 31, 0, 0, 0, DateTimeKind.Utc);
            if ((model.CropTypeId == (int)NMP.Commons.Enums.CropTypes.WinterOilseedRape ||
                 model.CropTypeId == (int)NMP.Commons.Enums.CropTypes.Grass) &&
                WarningWithinPeriod.IsApplicationDateWithinDateRange(model.ApplicationDate, endOfOctober, endDate) &&
                (model.CountryId == (int)NMP.Commons.Enums.FarmCountry.England))
            {
                //warning excel sheet row no. 17
                WarningResponse warning = await _warningLogic.FetchWarningByCountryIdAndWarningKeyAsync(
                    model.CountryId, NMP.Commons.Enums.WarningKey.HighNOrganicManureDateOnly.ToString());
                model.ClosedPeriodWarningHeader = warning.Header;
                model.ClosedPeriodWarningCodeID = warning.WarningCodeID;
                model.ClosedPeriodWarningLevelID = warning.WarningLevelID;
                model.IsClosedPeriodWarning = true;
                model.ClosedPeriodWarningPara1 = warning.Para1;
                model.ClosedPeriodWarningPara3 = warning.Para3;
            }
        }

        private void AddErrorIfNull(object? value, string key, string errorMessage)
        {
            if (value is null || (value is string str && string.IsNullOrWhiteSpace(str)))
            {
                ModelState.AddModelError(key, errorMessage);
            }
        }
        [HttpGet("CopyExistingFarmAndFieldDetails/{sid?}")]
        public async Task<IActionResult> CopyExistingFarmAndFieldDetails(string? sid)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog}  CopyExistingFarmAndFieldDetails() action called");
            MannerEstimationStep14ViewModel? model = _mannerEstimationLogic.GetMannerEstimationStep14();
            ViewBag.IsBack = _mannerEstimationProtector.Protect(Resource.lblTrue);
            try
            {
                BindSessionIdInViewBeg(sid);
                if (model == null)
                {
                    _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in CopyExistingFarmAndFieldDetails() action");
                    return RedirectToDashboard();
                }

                (_, bool isAnyFarmExists) = await BindAllFarmList(Resource.lblTrue);
                if (isAnyFarmExists)
                {
                    return View(model);
                }
                else
                {
                    return RedirectToAction(_farmNameKey, new { sid = sid });
                }

            }
            catch (HttpRequestException hre)
            {
                _logger.LogError(hre, $"{_mannerEstimationControllerForLog}  HttpRequestException in CopyExistingFarmAndFieldDetails() action");
                return Functions.RedirectToErrorHandler((int)(hre.StatusCode ?? HttpStatusCode.InternalServerError));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{_mannerEstimationControllerForLog}  Exception in CopyExistingFarmAndFieldDetails() action");
                return Functions.RedirectToErrorHandler((int)HttpStatusCode.InternalServerError);
            }
        }

        [HttpPost("CopyExistingFarmAndFieldDetails/{sessionId?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CopyExistingFarmAndFieldDetails([FromRoute] string? sessionId, MannerEstimationStep14ViewModel model)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog}  CopyExistingFarmAndFieldDetails() post action called");
            try
            {
                ViewBag.IsBack = _mannerEstimationProtector.Protect(Resource.lblTrue);
                BindSessionIdInViewBeg(sessionId);

                if (!model.IsCopyExistingFarmAndFieldDetails.HasValue)
                {
                    ModelState.AddModelError("IsCopyExistingFarmAndFieldDetails", Resource.MsgSelectWheatherYouWantToUseExisting);
                }

                if (!ModelState.IsValid)
                {
                    model = _mannerEstimationLogic.GetMannerEstimationStep14();
                    if (model == null)
                    {
                        _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in CopyExistingFarmAndFieldDetails() action");
                        return RedirectToDashboard();
                    }
                    await BindAllFarmList(Resource.lblTrue);
                    return View(model);
                }

                model = _mannerEstimationLogic.SetMannerEstimationStep14(model);
                string action = _farmNameKey;
                if (model.IsCopyExistingFarmAndFieldDetails.HasValue && model.IsCopyExistingFarmAndFieldDetails.Value)
                {
                    action = "FarmToCopy";
                }

                return model.IsCheckAnswer ? RedirectToAction(_updateApplicationDataActionName, new { sid = sessionId }) : RedirectToAction(action, new { sid = sessionId });
            }
            catch (HttpRequestException hre)
            {
                _logger.LogError(hre, $"{_mannerEstimationControllerForLog}  HttpRequestException in CopyExistingFarmAndFieldDetails() action");
                return Functions.RedirectToErrorHandler((int)(hre.StatusCode ?? HttpStatusCode.InternalServerError));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{_mannerEstimationControllerForLog}  Exception in CopyExistingFarmAndFieldDetails() post action");
                return Functions.RedirectToErrorHandler((int)HttpStatusCode.InternalServerError);
            }

        }

        private async Task<(List<SelectListItem>, bool)> BindAllFarmList(string? q = null)
        {
            Guid organisationId = GetOrganisationId();
            List<SelectListItem> farmsWithFields = new List<SelectListItem>();
            (List<Farm> farmList, _) = await _farmLogic.FetchFarmByOrgIdAsync(organisationId);
            bool isAnyFarmExists = farmList.Any();
            if (!string.IsNullOrWhiteSpace(q))
            {
                return (farmsWithFields, isAnyFarmExists);
            }
            foreach (var farm in farmList)
            {
                (_, var fields) = await _fieldLogic.FetchFieldByFarmId(farm.ID ?? 0, true.ToString());

                if (fields != null && fields.Any())
                {
                    farmsWithFields.Add(new SelectListItem
                    {
                        Value = farm.ID.ToString(),
                        Text = farm.Name
                    });
                }
            }
            return (farmsWithFields, isAnyFarmExists);
        }

        [HttpGet("FarmToCopy/{sid?}")]
        public async Task<IActionResult> FarmToCopy(string? sid)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog}  FarmToCopy() action called");
            MannerEstimationStep15ViewModel? model = _mannerEstimationLogic.GetMannerEstimationStep15();
            try
            {
                if (model == null)
                {
                    _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in FarmToCopy() action");
                    return RedirectToDashboard();
                }
                BindSessionIdInViewBeg(sid);
                (List<SelectListItem> farmsWithFields, bool isAnyFarmExists) = await BindAllFarmList();
                if (isAnyFarmExists)
                {
                    ViewBag.FarmList = farmsWithFields;
                }
                return View(model);
            }
            catch (HttpRequestException hre)
            {
                _logger.LogError(hre, $"{_mannerEstimationControllerForLog}  HttpRequestException in FarmToCopy() action");
                return Functions.RedirectToErrorHandler((int)(hre.StatusCode ?? HttpStatusCode.InternalServerError));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{_mannerEstimationControllerForLog}  Exception in FarmToCopy() action");
                return Functions.RedirectToErrorHandler((int)HttpStatusCode.InternalServerError);
            }
        }

        [HttpPost("FarmToCopy/{sessionId?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> FarmToCopy([FromRoute] string? sessionId, MannerEstimationStep15ViewModel model)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog}  FarmToCopy() post action called");
            try
            {
                (List<SelectListItem> farmsWithFields, bool isAnyFarmExists) = await BindAllFarmList();
                if (!model.FarmId.HasValue)
                {
                    ModelState.AddModelError("FarmId", string.Format(Resource.MsgSelectAnJourneyName, Resource.lblFarm));
                }
                else
                {
                    string farmName = farmsWithFields?.FirstOrDefault(x => x.Value == model.FarmId.ToString())?.Text;
                    Guid organisationId = GetOrganisationId();
                    bool isExist = await _mannerEstimationLogic.FetchIsExistMannerFarmByOrgIdAndName(organisationId, farmName);
                    if (isExist)
                    {
                        ModelState.AddModelError("FarmId", Resource.MsgFarmNameAlreadyExist);
                    }
                }
                BindSessionIdInViewBeg(sessionId);
                if (!ModelState.IsValid)
                {
                    MannerEstimationStep15ViewModel? mannerEstimationStep15ViewModel = _mannerEstimationLogic.GetMannerEstimationStep15();
                    if (mannerEstimationStep15ViewModel == null)
                    {
                        _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in UpdateNutrientValues() action");
                        return RedirectToDashboard();
                    }
                    mannerEstimationStep15ViewModel.FarmId = model.FarmId;

                    if (isAnyFarmExists)
                    {
                        ViewBag.FarmList = farmsWithFields;
                    }
                    return View(mannerEstimationStep15ViewModel);
                }

                model = _mannerEstimationLogic.SetMannerEstimationStep15(model);
                if (model == null)
                {
                    _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in UpdateNutrientValues() action");
                    return RedirectToDashboard();
                }
                return model.IsCheckAnswer ? RedirectToAction(_updateFieldOrCropDataActionName, new { sid = sessionId }) : RedirectToAction("FieldToCopy", new { sid = sessionId });
            }
            catch (HttpRequestException hre)
            {
                _logger.LogError(hre, "MannerEstimation  Controller :  HttpRequestException in FarmToCopy() action : {Message} {StackTrace}", hre.Message, hre.StackTrace);
                return Functions.RedirectToErrorHandler((int)(hre.StatusCode ?? HttpStatusCode.InternalServerError));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "MannerEstimation  Controller :   Exception in FarmToCopy() post action : {Message} {StackTrace}", ex.Message, ex.StackTrace);
                return Functions.RedirectToErrorHandler((int)HttpStatusCode.InternalServerError);
            }

        }
        private async Task<List<SelectListItem>> BindAllFieldList(int farmId)
        {
            List<SelectListItem> fieldList = new List<SelectListItem>();
            (_, var fields) = await _fieldLogic.FetchFieldByFarmId(farmId, true.ToString());

            foreach (var field in fields)
            {
                fieldList.Add(new SelectListItem
                {
                    Value = field.ID.ToString(),
                    Text = field.Name
                });
            }
            return fieldList;
        }
        [HttpGet("FieldToCopy/{sid?}")]
        public async Task<IActionResult> FieldToCopy(string? sid)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog}  FieldToCopy() action called");
            MannerEstimationStep16ViewModel? model = _mannerEstimationLogic.GetMannerEstimationStep16();
            try
            {
                if (model == null)
                {
                    _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in FieldToCopy() action");
                    return RedirectToDashboard();
                }
                BindSessionIdInViewBeg(sid);
                List<SelectListItem> fieldList = await BindAllFieldList(model.FarmId.Value);
                if (fieldList.Count > 0)
                {
                    ViewBag.FieldList = fieldList;
                }
                return View(model);
            }
            catch (HttpRequestException hre)
            {

                _logger.LogError(
    hre,
    "MannerEstimation Controller : Exception in FieldToCopy({SessionId}) post action : {Message}, {StackTrace}",
    sid,
    hre.Message,
 hre.StackTrace);
                return Functions.RedirectToErrorHandler((int)(hre.StatusCode ?? HttpStatusCode.InternalServerError));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
    "MannerEstimation Controller : Exception in FieldToCopy({SessionId}) post action : {Message}, {StackTrace}",
    sid,
    ex.Message,
 ex.StackTrace);
                return Functions.RedirectToErrorHandler((int)HttpStatusCode.InternalServerError);
            }
        }
        [HttpPost("FieldToCopy/{sessionId?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> FieldToCopy([FromRoute] string? sessionId, MannerEstimationStep16ViewModel model)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog}  FieldToCopy() post action called");
            try
            {
                BindSessionIdInViewBeg(sessionId);
                if (!model.FieldId.HasValue)
                {
                    ModelState.AddModelError("FieldId", string.Format(Resource.MsgSelectAnJourneyName, Resource.lblField));
                }

                if (!ModelState.IsValid)
                {
                    model = _mannerEstimationLogic.GetMannerEstimationStep16();
                    if (model == null)
                    {
                        _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in FieldToCopy() action");
                        return RedirectToDashboard();
                    }
                    List<SelectListItem> fieldList = await BindAllFieldList(model.FarmId.Value);
                    if (fieldList.Count > 0)
                    {
                        ViewBag.FieldList = fieldList;
                    }
                    return View(model);
                }

                model = _mannerEstimationLogic.SetMannerEstimationStep16(model);
                if (model == null)
                {
                    _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in FieldToCopy() action");
                    return RedirectToDashboard();
                }
                MannerEstimationStep15ViewModel mannerEstimationStep15ViewModel = _mannerEstimationLogic.GetMannerEstimationStep15();
                if (mannerEstimationStep15ViewModel.FarmId != null && model.FieldId != null)
                {
                    await _mannerEstimationLogic.CopiedFarmAndFieldData(mannerEstimationStep15ViewModel.FarmId.Value, model.FieldId.Value, sessionId);
                }
                return model.IsCheckAnswer ? RedirectToAction(_updateFieldOrCropDataActionName, new { sid = sessionId }) : RedirectToAction(_cropGroupKey, new { sid = sessionId });
            }
            catch (HttpRequestException hre)
            {
                _logger.LogError(
    hre,
    "MannerEstimation Controller : HttpRequestException in FieldToCopy({SessionId}) post action : {Message}, {StackTrace}",
    sessionId,
    hre.Message,
    hre.StackTrace);
                return Functions.RedirectToErrorHandler((int)(hre.StatusCode ?? HttpStatusCode.InternalServerError));
            }
            catch (Exception ex)
            {
                _logger.LogError(
    ex,
    "MannerEstimation Controller : Exception in FieldToCopy({SessionId}) post action : {Message}, {StackTrace}",
    sessionId,
    ex.Message,
    ex.StackTrace);
                return Functions.RedirectToErrorHandler((int)HttpStatusCode.InternalServerError);
            }

        }
        [HttpGet("IsFarmOrganic/{sid?}")]
        public async Task<IActionResult> IsFarmOrganic(string? sid, string? q)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog}  IsFarmOrganic() action called");
            if (!string.IsNullOrWhiteSpace(q))
            {
                await BindFarmFieldOrCropDataUpdate(q);
            }
            BindSessionIdInViewBeg(sid);
            MannerEstimationStep17ViewModel? model = _mannerEstimationLogic.GetMannerEstimationStep17();
            if (model == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in IsFarmOrganic() action");
                return RedirectToDashboard();
            }
            MannerEstimationViewModel? mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession();
            if (mannerEstimationViewModel != null && mannerEstimationViewModel.MannerEstimationStep2 != null && mannerEstimationViewModel.MannerEstimationStep2.CountryID == (int)NMP.Commons.Enums.FarmCountry.Scotland)
            {
                model.IsFarmOrganic = false;
                _mannerEstimationLogic.SetMannerEstimationStep17(model);
                return RedirectToAction(_fieldNameKey, new { sid = sid });
            }
            BindMannerFarmNameAndIdOnNavigation(sid);
            return View(model);


        }

        [HttpPost("IsFarmOrganic/{sessionId?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> IsFarmOrganic([FromRoute] string? sessionId, MannerEstimationStep17ViewModel model)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog}  IsFarmOrganic() post action called");
            try
            {
                if (!model.IsFarmOrganic.HasValue)
                {
                    ModelState.AddModelError(_isFarmOrganicKey, Resource.MsgSelectWhetherYouAreARegisteredOrganicProducer);
                }
                BindSessionIdInViewBeg(sessionId);
                BindMannerFarmNameAndIdOnNavigation(sessionId);

                if (!ModelState.IsValid)
                {
                    model = _mannerEstimationLogic.GetMannerEstimationStep17();
                    if (model == null)
                    {
                        _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in IsFarmOrganic() action");
                        return RedirectToDashboard();
                    }
                    return View(model);
                }

                _mannerEstimationLogic.SetMannerEstimationStep17(model);

                return RedirectToAction(_fieldNameKey, new { sid = sessionId });
            }
            catch (HttpRequestException hre)
            {
                _logger.LogError(hre, $"{_mannerEstimationControllerForLog}  HttpRequestException in IsFarmOrganic() action");
                return Functions.RedirectToErrorHandler((int)(hre.StatusCode ?? HttpStatusCode.InternalServerError));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{_mannerEstimationControllerForLog}  Exception in IsFarmOrganic() post action");
                return Functions.RedirectToErrorHandler((int)HttpStatusCode.InternalServerError);
            }

        }

        private async Task BindAllTopsoilList()
        {
            (List<CommonResponse>? topsoilList, _) = await _mannerLogic.FetchTopsoilList();

            ViewBag.TopsoilList = topsoilList?.Select(x => new SelectListItem
            {
                Value = x.Id.ToString(),
                Text = x.Name
            }).ToList();

        }
        [HttpGet("TopSoil/{sid?}")]
        public async Task<IActionResult> TopSoil(string? sid, string? q)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog}  TopSoil() action called");
            if (!string.IsNullOrWhiteSpace(q))
            {
                await BindFarmFieldOrCropDataUpdate(q);
            }
            BindSessionIdInViewBeg(sid);
            MannerEstimationStep18ViewModel? model = _mannerEstimationLogic.GetMannerEstimationStep18();
            try
            {
                if (model == null)
                {
                    _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in TopSoil() action");
                    return RedirectToDashboard();
                }
                await BindAllTopsoilList();
                BindMannerFarmNameAndIdOnNavigation(sid);
                return View(model);
            }
            catch (HttpRequestException hre)
            {
                _logger.LogError(hre, $"{_mannerEstimationControllerForLog}  HttpRequestException in TopSoil() action");
                return Functions.RedirectToErrorHandler((int)(hre.StatusCode ?? HttpStatusCode.InternalServerError));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{_mannerEstimationControllerForLog}  Exception in TopSoil() action");
                return Functions.RedirectToErrorHandler((int)HttpStatusCode.InternalServerError);
            }
        }

        [HttpPost("TopSoil/{sessionId?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TopSoil([FromRoute] string? sessionId, MannerEstimationStep18ViewModel model)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog}  TopSoil() post action called");
            try
            {
                BindSessionIdInViewBeg(sessionId);
                if (!model.TopSoilId.HasValue)
                {
                    ModelState.AddModelError("TopSoilId", Resource.MsgSelectAnOptionBeforeContinuing);
                }

                BindMannerFarmNameAndIdOnNavigation(sessionId);
                if (!ModelState.IsValid)
                {
                    model = _mannerEstimationLogic.GetMannerEstimationStep18();
                    if (model == null)
                    {
                        _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in TopSoil() action");
                        return RedirectToDashboard();
                    }
                    await BindAllTopsoilList();
                    return View(model);
                }

                _mannerEstimationLogic.SetMannerEstimationStep18(model);

                MannerEstimationViewModel? mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession();
                if (mannerEstimationViewModel == null)
                {
                    _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in IsFarmOrganic() action");
                    return RedirectToDashboard();
                }
                return (!string.IsNullOrWhiteSpace(mannerEstimationViewModel.EncryptedMannerEstimationId) && string.IsNullOrWhiteSpace(mannerEstimationViewModel.EncryptedSoilOrCropTypeChangeCounter)) ? RedirectToAction(_updateFieldOrCropDataActionName, new { sid = sessionId }) : RedirectToAction("SubSoil", new { sid = sessionId });
            }
            catch (Exception ex)
            {
                return HandleException(ex, _topSoilKey);
            }

        }

        private IActionResult HandleException(Exception ex, string actionName)
        {
            if (ex is HttpRequestException hre)
            {
                _logger.LogError(
                    hre,
                    "MannerEstimation Controller : HttpRequestException in {Action} action : {Message} {StackTrace}",
                    actionName,
                    hre.Message,
                    hre.StackTrace);

                return Functions.RedirectToErrorHandler((int)(hre.StatusCode ?? HttpStatusCode.InternalServerError));
            }

            _logger.LogError(
                ex,
                "MannerEstimation Controller : Exception in {Action} post action : {Message} {StackTrace}",
                actionName,
                ex.Message,
                ex.StackTrace);

            return Functions.RedirectToErrorHandler((int)HttpStatusCode.InternalServerError);
        }
        private async Task BindAllSubsoilList()
        {
            (List<CommonResponse>? subsoilList, _) = await _mannerLogic.FetchSubsoilList();

            ViewBag.SubsoilList = subsoilList?.Select(x => new SelectListItem
            {
                Value = x.Id.ToString(),
                Text = x.Name
            }).ToList();

        }
        [HttpGet("SubSoil/{sid?}")]
        public async Task<IActionResult> SubSoil(string? sid, string? q)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog}  SubSoil() action called");
            BindSessionIdInViewBeg(sid);
            if (!string.IsNullOrWhiteSpace(q))
            {
                await BindFarmFieldOrCropDataUpdate(q);
            }
            MannerEstimationStep19ViewModel? model = _mannerEstimationLogic.GetMannerEstimationStep19();
            try
            {
                if (model == null)
                {
                    _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in SubSoil() action");
                    return RedirectToDashboard();
                }
                await BindAllSubsoilList();
                BindMannerFarmNameAndIdOnNavigation(sid);
                return View(model);
            }
            catch (HttpRequestException hre)
            {
                _logger.LogError(hre, $"{_mannerEstimationControllerForLog}  HttpRequestException in SubSoil() action");
                return Functions.RedirectToErrorHandler((int)(hre.StatusCode ?? HttpStatusCode.InternalServerError));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{_mannerEstimationControllerForLog}  Exception in SubSoil() action");
                return Functions.RedirectToErrorHandler((int)HttpStatusCode.InternalServerError);
            }
        }
        [HttpPost("SubSoil/{sessionId?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubSoil([FromRoute] string? sessionId, MannerEstimationStep19ViewModel model)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog}  SubSoil() post action called");
            try
            {
                BindSessionIdInViewBeg(sessionId);
                if (!model.SubSoilId.HasValue)
                {
                    ModelState.AddModelError("SubSoilId", Resource.MsgSelectAnOptionBeforeContinuing);
                }
                BindMannerFarmNameAndIdOnNavigation(sessionId);

                if (!ModelState.IsValid)
                {
                    model = _mannerEstimationLogic.GetMannerEstimationStep19();
                    if (model == null)
                    {
                        _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in SubSoil() action");
                        return RedirectToDashboard();
                    }
                    await BindAllSubsoilList();
                    return View(model);
                }
                _mannerEstimationLogic.SetMannerEstimationStep19(model);

                MannerEstimationViewModel? mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession();
                if (mannerEstimationViewModel == null)
                {
                    _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in SubSoil() action");
                    return RedirectToDashboard();
                }
                if (!string.IsNullOrWhiteSpace(mannerEstimationViewModel.EncryptedSoilOrCropTypeChangeCounter))
                {
                    return RedirectToAction(_applicationDateKey, new { sid = sessionId });
                }

                return (!string.IsNullOrWhiteSpace(mannerEstimationViewModel.EncryptedMannerEstimationId)) ? RedirectToAction(_updateFieldOrCropDataActionName, new { sid = sessionId }) : RedirectToAction(_cropGroupKey, new { sid = sessionId });
            }
            catch (Exception ex)
            {
                return HandleException(ex, _topSoilKey);
            }

        }
        [HttpGet("SowingDate/{sid?}")]
        public async Task<IActionResult> SowingDate(string? sid, string? q)
        {
            _logger.LogTrace("Crop Controller : SowingDate action called");
            BindSessionIdInViewBeg(sid);
            if (!string.IsNullOrWhiteSpace(q))
            {
                await BindFarmFieldOrCropDataUpdate(q);
            }
            MannerEstimationStep20ViewModel? model = _mannerEstimationLogic.GetMannerEstimationStep20();
            if (model == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in SowingDate() action");
                return RedirectToDashboard();
            }
            try
            {
                BindMannerFarmNameAndIdOnNavigation(sid);
                return View(model);
            }
            catch (HttpRequestException hre)
            {
                _logger.LogError(hre, $"{_mannerEstimationControllerForLog}  HttpRequestException in SowingDate() action");
                return Functions.RedirectToErrorHandler((int)(hre.StatusCode ?? HttpStatusCode.InternalServerError));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{_mannerEstimationControllerForLog}  Exception in SowingDate() action");
                return Functions.RedirectToErrorHandler((int)HttpStatusCode.InternalServerError);
            }
        }

        [HttpPost("SowingDate/{sessionId?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SowingDate([FromRoute] string? sessionId, MannerEstimationStep20ViewModel model)
        {
            _logger.LogTrace("Manner estimation Controller : SowingDate() post action called");
            try
            {
                BindSessionIdInViewBeg(sessionId);
                model = await ValidateSowingDatePost(model);
                BindMannerFarmNameAndIdOnNavigation(sessionId);
                if (model.SowingDate != null)
                {
                    ValidateCropSpecificRules(model);                    
                }
                MannerEstimationStep20ViewModel? mannerEstimationStep20ViewModel = _mannerEstimationLogic.GetMannerEstimationStep20();
                if (mannerEstimationStep20ViewModel == null)
                {
                    _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in SowingDate() action");
                    return RedirectToDashboard();
                }
                if (!ModelState.IsValid)
                {
                    mannerEstimationStep20ViewModel.SowingDate = model.SowingDate;
                    return View(mannerEstimationStep20ViewModel);
                }
                MannerEstimationViewModel? mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession();
                if (mannerEstimationViewModel != null && mannerEstimationStep20ViewModel.SowingDate != model.SowingDate&&!mannerEstimationViewModel.IsCropTypeChange)
                {
                    mannerEstimationViewModel.IsSowingDateChange = true;
                    _mannerEstimationLogic.SetMannerEstimationToSession(mannerEstimationViewModel);
                }
                if (mannerEstimationViewModel != null && !string.IsNullOrWhiteSpace(mannerEstimationViewModel?.EncryptedMannerEstimationId) && mannerEstimationViewModel.IsSowingDateChange && mannerEstimationViewModel.IsComingForSowingDateChange)
                {
                    await _mannerEstimationLogic.SetMannerEstimationStep20(model);
                    return RedirectToAction(_conditionsAffectingNutrients, new { sid = sessionId });
                }

                await _mannerEstimationLogic.SetMannerEstimationStep20(model);

                if (mannerEstimationViewModel != null && !string.IsNullOrWhiteSpace(mannerEstimationViewModel.EncryptedSoilOrCropTypeChangeCounter) && (mannerEstimationViewModel.IsCropGroupChange || mannerEstimationViewModel.IsCropTypeChange))
                {
                    return RedirectToAction(_applicationDateKey, new { sid = sessionId });
                }
                return (!string.IsNullOrWhiteSpace(mannerEstimationViewModel?.EncryptedMannerEstimationId)) ? RedirectToAction(_updateFieldOrCropDataActionName, new { sid = sessionId }) : RedirectToAction(_manureGroupKey, new { sid = sessionId });

            }
            catch (Exception ex)
            {
                TempData["SowingDateError"] = ex.Message;
                return View(model);
            }
        }
        private async Task<MannerEstimationStep20ViewModel> ValidateSowingDatePost(MannerEstimationStep20ViewModel model)
        {
            if (!ModelState.IsValid && ModelState.ContainsKey(_sowingDate))
            {
                var entry = ModelState[_sowingDate];
                var error = entry?.Errors.FirstOrDefault()?.ErrorMessage;

                if (error != null && IsDateFormatError(error))
                {
                    entry.Errors.Clear();
                    entry.Errors.Add(Resource.MsgTheDateMustInclude);
                }
            }
            ValidateRequiredDate(model);
            return model;
        }
        private static bool IsDateFormatError(string error)
        {
            string[] patterns = CommonHelpers.DatePattern();
            return patterns.Any(p => error.Equals(string.Format(p, _sowingDate)));
        }

        private void ValidateCropSpecificRules(MannerEstimationStep20ViewModel model)
        {
            MannerEstimationStep9ViewModel mannerEstimationStep9ViewModel = _mannerEstimationLogic.GetMannerEstimationStep9();
            var cropType = mannerEstimationStep9ViewModel.CropTypeId;

            bool isWinterCrop =
                cropType == (int)NMP.Commons.Enums.CropTypes.WinterWheat ||
                cropType == (int)NMP.Commons.Enums.CropTypes.WinterTriticale ||
                cropType == (int)NMP.Commons.Enums.CropTypes.ForageWinterTriticale ||
                cropType == (int)NMP.Commons.Enums.CropTypes.WholecropWinterWheat;

            var date = model.SowingDate;

            if (isWinterCrop && date != null && date.Value.Month is >= 2 and <= 6)
            {
                ModelState.AddModelError(_sowingDate,
                    string.Format(Resource.MsgForSowingDate, model.CropTypeName));
            }
        }

        private void ValidateRequiredDate(MannerEstimationStep20ViewModel model)
        {
            if (model.SowingDate == null)
            {
                ModelState.AddModelError(_sowingDate, Resource.MsgEnterADateBeforeContinuing);
            }
        }
        private async Task<List<ApplicationMethodResponse>> BindViewBegForApplicationMethod(MannerEstimationStep23ViewModel model)
        {
            (var manureType, _) = await _mannerLogic.FetchManureTypeByManureTypeId(model.ManureTypeId.Value);
            bool isLiquid = manureType?.IsLiquid ?? false;

            int fieldType = model.CropGroupId == (int)NMP.Commons.Enums.CropGroup.Grass ? (int)NMP.Commons.Enums.FieldType.Grass : (int)NMP.Commons.Enums.FieldType.Arable;
            (List<ApplicationMethodResponse> applicationMethodList, _) = await _mannerLogic.FetchApplicationMethodList(fieldType, isLiquid);
            if (applicationMethodList.Count > 0)
            {
                ViewBag.ApplicationMethodList = applicationMethodList.OrderBy(a => a.SortOrder).ToList();
            }

            return applicationMethodList;
        }
        [HttpGet("ApplicationMethod/{sid?}")]
        public async Task<IActionResult> ApplicationMethod(string? sid, string? q)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} ApplicationMethod() action called");
            BindSessionIdInViewBeg(sid);
            if (!string.IsNullOrWhiteSpace(q))
            {
                await BindApplicationDetailForUpdate(q);
            }

            MannerEstimationStep23ViewModel? model = _mannerEstimationLogic.GetMannerEstimationStep23();
            if (model == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in ApplicationMethod() action");
                return RedirectToDashboard();
            }
            BindMannerFarmNameAndIdOnNavigation(sid);
            List<ApplicationMethodResponse> applicationMethodList = await BindViewBegForApplicationMethod(model);

            model.ApplicationMethodCount = applicationMethodList.Count;
            if (applicationMethodList.Count == 1)
            {
                model.ApplicationMethodId = applicationMethodList[0].ID;
                await _mannerEstimationLogic.SetMannerEstimationStep23(model);
                MannerEstimationViewModel? mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession();
                if (!string.IsNullOrWhiteSpace(mannerEstimationViewModel.EncryptedSoilOrCropTypeChangeCounter))
                {

                    return RedirectToAction(_applicationRateMethodAction, new { sid = sid });
                }
                return RedirectToAction("DefaultNutrientValues", new { sid = sid });
            }
            await _mannerEstimationLogic.SetMannerEstimationStep23(model);

            return View(model);
        }

        [HttpPost("ApplicationMethod/{sessionId?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApplicationMethod([FromRoute] string? sessionId, MannerEstimationStep23ViewModel model)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog}  ApplicationMethod() post action called");
            try
            {
                BindSessionIdInViewBeg(sessionId);
                if (!model.ApplicationMethodId.HasValue)
                {
                    ModelState.AddModelError("ApplicationMethodId", Resource.MsgSelectAnOptionBeforeContinuing);
                }
                BindMannerFarmNameAndIdOnNavigation(sessionId);

                MannerEstimationStep23ViewModel? mannerEstimationStep23ViewModel = _mannerEstimationLogic.GetMannerEstimationStep23();
                if (mannerEstimationStep23ViewModel == null)
                {
                    _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in ApplicationMethod() action");
                    return RedirectToDashboard();
                }
                List<ApplicationMethodResponse> applicationMethodList = await BindViewBegForApplicationMethod(mannerEstimationStep23ViewModel);

                model.ApplicationMethodCount = applicationMethodList.Count;
                if (!ModelState.IsValid)
                {
                    mannerEstimationStep23ViewModel.ApplicationMethodId = model.ApplicationMethodId;
                    return View(mannerEstimationStep23ViewModel);
                }

                model = await _mannerEstimationLogic.SetMannerEstimationStep23(model);
                MannerEstimationViewModel? mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession();
                if (!string.IsNullOrWhiteSpace(mannerEstimationViewModel.EncryptedSoilOrCropTypeChangeCounter))
                {
                    return RedirectToAction(_applicationRateMethodAction, new { sid = sessionId });
                }
                if (!string.IsNullOrWhiteSpace(mannerEstimationViewModel.EncryptedMannerEstimationId) && !mannerEstimationViewModel.IsComingForAddNewApplication && !mannerEstimationViewModel.MannerEstimationStep12.IsManureTypeChange && model.IsApplicationMethodChange)
                {
                    return RedirectToAction(_incorporationMethodAction, new { sid = sessionId });
                }

                return (!string.IsNullOrWhiteSpace(mannerEstimationViewModel.EncryptedMannerEstimationId) && !mannerEstimationViewModel.IsComingForAddNewApplication && !mannerEstimationViewModel.MannerEstimationStep12.IsManureTypeChange) ? RedirectToAction(_updateApplicationDataActionName, new { sid = sessionId }) : RedirectToAction("DefaultNutrientValues", new { sid = sessionId });
            }
            catch (HttpRequestException hre)
            {
                _logger.LogError(hre, $"{_mannerEstimationControllerForLog}  HttpRequestException in ApplicationMethod() action");
                return Functions.RedirectToErrorHandler((int)(hre.StatusCode ?? HttpStatusCode.InternalServerError));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{_mannerEstimationControllerForLog}  Exception in ApplicationMethod() post action");
                return Functions.RedirectToErrorHandler((int)HttpStatusCode.InternalServerError);
            }

        }
        [HttpGet("DefaultNutrientValues/{sid?}")]
        public async Task<IActionResult> DefaultNutrientValues(string? sid, string? q)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} DefaultNutrientValues() action called");
            BindSessionIdInViewBeg(sid);
            if (!string.IsNullOrWhiteSpace(q))
            {
                await BindApplicationDetailForUpdate(q);
            }

            MannerEstimationStep24ViewModel? model = await _mannerEstimationLogic.GetMannerEstimationStep24();
            if (model == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in DefaultNutrientValues() action");
                return RedirectToDashboard();
            }

            BindMannerFarmNameAndIdOnNavigation(sid);
            if (Functions.IsOtherManureType(model.ManureType.Id))
            {
                model.DefaultNutrientValue = false;
                await _mannerEstimationLogic.SetMannerEstimationStep24(model);
                return RedirectToAction("ManualNutrientValues", new { sid = sid });
            }
            return View(model);
        }
        [HttpPost("DefaultNutrientValues/{sessionId?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DefaultNutrientValues([FromRoute] string? sessionId, MannerEstimationStep24ViewModel model)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog}  DefaultNutrientValues() post action called");
            try
            {
                BindSessionIdInViewBeg(sessionId);
                BindMannerFarmNameAndIdOnNavigation(sessionId);
                if (!model.DefaultNutrientValue.HasValue)
                {
                    ModelState.AddModelError("DefaultNutrientValue", Resource.MsgSelectAnOptionBeforeContinuing);
                }

                if (!ModelState.IsValid)
                {
                    model = await _mannerEstimationLogic.GetMannerEstimationStep24();
                    if (model == null)
                    {
                        _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in DefaultNutrientValues() action");
                        return RedirectToDashboard();
                    }
                    return View(model);
                }

                model = await _mannerEstimationLogic.SetMannerEstimationStep24(model);
                if (model == null)
                {
                    _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in DefaultNutrientValues() action");
                    return RedirectToDashboard();
                }
                if (!model.DefaultNutrientValue.Value)
                {
                    MannerEstimationViewModel? mannerEstimationView = _mannerEstimationLogic.GetMannerEstimationFromSession();
                    bool isDefaultValue = true;
                    if (mannerEstimationView != null && mannerEstimationView.MannerEstimationStep25 != null && mannerEstimationView.MannerEstimationStep25.IsCalculateBasedOnDryMatter)
                    {
                        isDefaultValue = false;
                    }
                    return RedirectToAction(_manualNutrientValuesKey, new { sid = sessionId, r = !isDefaultValue ? _mannerEstimationProtector.Protect(isDefaultValue.ToString()) : null });
                }

                MannerEstimationViewModel? mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession();
                return (!string.IsNullOrWhiteSpace(mannerEstimationViewModel?.EncryptedMannerEstimationId) && !mannerEstimationViewModel.IsComingForAddNewApplication && !model.IsManureTypeChange) ? RedirectToAction(_updateApplicationDataActionName, new { sid = sessionId }) : RedirectToAction(_applicationRateMethodAction, new { sid = sessionId });
            }
            catch (HttpRequestException hre)
            {
                _logger.LogError(hre, "MannerEstimation  Controller :   HttpRequestException in DefaultNutrientValues() action : {Message} {StackTrace}", hre.Message, hre.StackTrace);
                return Functions.RedirectToErrorHandler((int)(hre.StatusCode ?? HttpStatusCode.InternalServerError));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "MannerEstimation  Controller :   Exception in DefaultNutrientValues() post action : {Message} {StackTrace}", ex.Message, ex.StackTrace);
                return Functions.RedirectToErrorHandler((int)HttpStatusCode.InternalServerError);
            }

        }
        private void ReplaceNumericError(string key, string validationLabel, string displayLabel)
        {
            if (ModelState.ContainsKey(key) && ModelState[key].Errors.Count > 0)
            {
                var errorMessage = ModelState[key].Errors[0].ErrorMessage;
                string expectedMessage = string.Format(Resource.lblEnterNumericValue, ModelState[key].RawValue, validationLabel);
                if (string.Equals(errorMessage, expectedMessage))
                {
                    ModelState[key].Errors.Clear();
                    ModelState[key].Errors.Add(string.Format(Resource.MsgEnterDataOnlyInNumber, displayLabel));
                }
            }
        }
        private void ReplaceNumericRangeError(string key, string validationLabel, string displayLabel)
        {
            if (ModelState.ContainsKey(key))
            {
                var errorMessage = ModelState[key].Errors[0].ErrorMessage;
                string expectedMessage = string.Format(Resource.lblEnterNumericValue, ModelState[key].RawValue, validationLabel);
                if (string.Equals(errorMessage, expectedMessage))
                {
                    ModelState[key].Errors.Clear();
                    ModelState[key].Errors.Add(string.Format(Resource.MsgEnterAValueBetween0And9999, displayLabel));
                }
            }
        }
        private void ValidateNutrientValues(MannerEstimationStep25ViewModel model)
        {
            if (model.N != null && model.NH4N != null && model.UricAcid != null && model.NO3N != null)
            {
                decimal totalValue = model.NH4N.Value + model.UricAcid.Value + model.NO3N.Value;
                if (model.N < totalValue)
                {
                    ModelState.AddModelError("N", Resource.lblTotalNitrogenMustBeGreaterOrEqualToAmmoniumUricacidNitrate);
                }
            }

            ValidateDryMatter(model);
            MinMaxValidationForDryMatterAndTotalN(model.N, "N", Resource.lblTotalNitrogenN.ToLower(), 0, 297);
            ValidateNH4NUricAcidNO3NAndP2O5(model);

        }
        private static bool IsValidDecimal(decimal? value) =>
    value.HasValue &&
                   Math.Round(value.Value, 2) == value.Value;


        private void ValidateDryMatter(MannerEstimationStep25ViewModel model)
        {
            if (model.DryMatterPercent != null)
            {
                if (model.IsManureTypeLiquid.HasValue && model.IsManureTypeLiquid.Value)
                {
                    MinMaxValidationForDryMatterAndTotalN(model.DryMatterPercent, _dryMatterPercentKey, Resource.lblDryMatter.ToLower(), 0, 25);
                }
                else
                {
                    MinMaxValidationForDryMatterAndTotalN(model.DryMatterPercent, _dryMatterPercentKey, Resource.lblDryMatter.ToLower(), 0, 99);
                }
            }

            if (!IsValidDecimal(model.DryMatterPercent))
                ModelState.AddModelError(_dryMatterPercentKey,
                    string.Format(Resource.lblFarmAreaCanHaveOnlyTwoDecimalPlace, Resource.lblDryMatter.ToLower()));


        }

        private void MinMaxValidationForDryMatterAndTotalN(decimal? value,
    string fieldName,
    string displayName, decimal minValue,
    decimal maxValue)
        {
            if (fieldName == _dryMatterPercentKey && (value < minValue || value > maxValue))
            {
                ModelState.AddModelError(fieldName, string.Format(Resource.MsgMinMaxValidationForDryMatter, displayName, 0, maxValue));
            }
            else if (value < minValue || value > maxValue)
            {
                ModelState.AddModelError(fieldName, string.Format(Resource.MsgMinMaxValidation, displayName, maxValue));
            }
        }

        private void ValidateNH4NUricAcidNO3NAndP2O5(MannerEstimationStep25ViewModel model)
        {
            ValidateMaxValue(model.NH4N, "NH4N", Resource.lblAmmonium, 99);
            ValidateMaxValue(model.UricAcid, _uricAcidKey, Resource.lblUricAcid, 99);
            ValidateMaxValue(model.NO3N, "NO3N", Resource.lblNitrate, 99);
            ValidateMaxValue(model.P2O5, "P2O5", Resource.lblPhosphateP2O5, 99);
            ValidateMaxValue(model.K2O, "K2O", Resource.lblPotashK2O, 99);
            ValidateMaxValue(model.MgO, "MgO", Resource.lblMagnesiumMgO, 99);
            ValidateMaxValue(model.SO3, "SO3", Resource.lblSulphurSO3, 99);
            TwoDecimalValidationFoNutrientValues(model);
        }

        private void TwoDecimalValidationFoNutrientValues(MannerEstimationStep25ViewModel model)
        {
            if (!IsValidDecimal(model.NH4N))
                ModelState.AddModelError("NH4N",
                    string.Format(Resource.lblFarmAreaCanHaveOnlyTwoDecimalPlace, Resource.lblAmmoniumNForErrorMsg));
            if (!IsValidDecimal(model.UricAcid))
                ModelState.AddModelError(_uricAcidKey,
                    string.Format(Resource.lblFarmAreaCanHaveOnlyTwoDecimalPlace, Resource.lblUricAcidForError));
            if (!IsValidDecimal(model.NO3N))
                ModelState.AddModelError("NO3N",
                    string.Format(Resource.lblFarmAreaCanHaveOnlyTwoDecimalPlace, Resource.lblNitrateForErrorMsg));
            if (!IsValidDecimal(model.P2O5))
                ModelState.AddModelError("P2O5",
                    string.Format(Resource.lblFarmAreaCanHaveOnlyTwoDecimalPlace, Resource.lblPhosphateP2O5Lowercase));
            if (!IsValidDecimal(model.K2O))
                ModelState.AddModelError("K2O",
                    string.Format(Resource.lblFarmAreaCanHaveOnlyTwoDecimalPlace, Resource.lblPotashK2OLowecase));
            if (!IsValidDecimal(model.MgO))
                ModelState.AddModelError("MgO",
                    string.Format(Resource.lblFarmAreaCanHaveOnlyTwoDecimalPlace, Resource.lblMagnesiumForErrorMsg));
            if (!IsValidDecimal(model.SO3))
                ModelState.AddModelError("SO3",
                    string.Format(Resource.lblFarmAreaCanHaveOnlyTwoDecimalPlace, Resource.lblSulphurSO3Lowercase));
        }

        private void ValidateMaxValue(
    decimal? value,
    string fieldName,
    string displayName,
    decimal max)
        {
            if (value.HasValue && (value.Value < 0 || value.Value > max))
            {
                ModelState.AddModelError(
                    fieldName,
                    string.Format(Resource.MsgMinMaxValidation, displayName, max));
            }
        }
        [HttpGet("ManualNutrientValues/{sid?}")]
        public async Task<IActionResult> ManualNutrientValues(string? sid, string? q, string? r)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} ManualNutrientValues() action called");
            BindSessionIdInViewBeg(sid);
            if (!string.IsNullOrWhiteSpace(q))
            {
                await BindApplicationDetailForUpdate(q);
                r = true.ToString();
            }

            MannerEstimationStep25ViewModel? model =
    await _mannerEstimationLogic.GetMannerEstimationStep25(!string.IsNullOrWhiteSpace(r));

            if (model == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in ManualNutrientValues() action");
                return RedirectToDashboard();
            }

            BindMannerFarmNameAndIdOnNavigation(sid);
            return View(model);
        }
        [HttpPost("ManualNutrientValues/{sessionId?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ManualNutrientValues([FromRoute] string? sessionId, MannerEstimationStep25ViewModel model)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog}  ManualNutrientValues() post action called");
            try
            {
                BindSessionIdInViewBeg(sessionId);
                BindMannerFarmNameAndIdOnNavigation(sessionId);
                if (!ModelState.IsValid)
                {
                    model = await _mannerEstimationLogic.GetMannerEstimationStep25(false);
                    if (model == null)
                    {
                        _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in ManualNutrientValues() action");
                        return RedirectToDashboard();
                    }
                    ValidateManualNutrientValues();
                }

                if (model.IsManureTypeLiquid == null)
                {
                    MannerEstimationStep25ViewModel? sessionModel = await _mannerEstimationLogic.GetMannerEstimationStep25(false);
                    if (sessionModel == null)
                    {
                        _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in ManualNutrientValues() action");
                        return RedirectToDashboard();
                    }
                    model.IsManureTypeLiquid = sessionModel.IsManureTypeLiquid;
                }

                CheckNutrientValuesIfNull(model);
                ValidateNutrientValues(model);

                if (!ModelState.IsValid)
                {
                    model = await _mannerEstimationLogic.GetMannerEstimationStep25(false);
                    return View(model);
                }

                model = await _mannerEstimationLogic.SetMannerEstimationStep25(model, false);


                MannerEstimationViewModel? mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession();
                return (!string.IsNullOrWhiteSpace(mannerEstimationViewModel?.EncryptedMannerEstimationId) && !mannerEstimationViewModel.IsComingForAddNewApplication && !model.IsManureTypeChange) ? RedirectToAction(_updateApplicationDataActionName, new { sid = sessionId }) : RedirectToAction(_applicationRateMethodAction, new { sid = sessionId });
            }
            catch (Exception ex)
            {
                return HandleException(ex, _manualNutrientValuesKey);
            }

        }

        private void CheckNutrientValuesIfNull(MannerEstimationStep25ViewModel model)
        {
            AddErrorIfNull(model.DryMatterPercent, _dryMatterPercentKey, string.Format(Resource.MsgEnterTheValueBeforeContinuing, Resource.lblDryMatter.ToLower()));

            AddErrorIfNull(model.N, "N", string.Format(Resource.MsgEnterTheValueBeforeContinuing, Resource.lblTotalNitrogen.ToLower()));

            AddErrorIfNull(model.NH4N, "NH4N", string.Format(Resource.MsgEnterTheValueBeforeContinuing, Resource.lblAmmoniumForError));

            AddErrorIfNull(model.UricAcid, _uricAcidKey, string.Format(Resource.MsgEnterTheValueBeforeContinuing, Resource.MsgUricAcid));

            AddErrorIfNull(model.NO3N, "NO3N", string.Format(Resource.MsgEnterTheValueBeforeContinuing, Resource.lblNitrateForErrorMsg));

            AddErrorIfNull(model.P2O5, "P2O5", string.Format(Resource.MsgEnterTheValueBeforeContinuing, Resource.lblPhosphate.ToLower()));

            AddErrorIfNull(model.K2O, "K2O", string.Format(Resource.MsgEnterTheValueBeforeContinuing, Resource.lblPotash.ToLower()));

            AddErrorIfNull(model.SO3, "SO3", string.Format(Resource.MsgEnterTheValueBeforeContinuing, Resource.lblSulphur.ToLower()));

            AddErrorIfNull(model.MgO, "MgO", string.Format(Resource.MsgEnterTheValueBeforeContinuing, Resource.lblMagnesiumMgO.ToLower()));
        }

        private void ValidateManualNutrientValues()
        {
            ReplaceNumericError(_dryMatterPercentKey, Resource.lblDryMatterPercent, Resource.lblDryMatter);
            ReplaceNumericError(_nitrogenKey, Resource.lblN, Resource.lblTotalNitrogen);
            ReplaceNumericError(_ammoniaKey, Resource.lblNH4N, Resource.lblAmmonium);
            ReplaceNumericError(_uricAcidKey, Resource.lblUricAcidForError, Resource.lblUricAcid);
            ReplaceNumericError(_nO3NKey, Resource.lblNO3N, Resource.lblNitrogen);
            ReplaceNumericError(_p2O5Key, Resource.lblP2O5, Resource.lblTotalPhosphate);
            ReplaceNumericError(_k2OKey, Resource.lblK2O, Resource.lblTotalPotassium);
            ReplaceNumericError(_sO3Key, Resource.lblSO3, Resource.lblTotalSulphur);
            ReplaceNumericError(_mgOKey, Resource.lblMgO, Resource.lblMagnesiumMgO);
        }

        [HttpGet("ApplicationRateMethod/{sid?}")]
        public async Task<IActionResult> ApplicationRateMethod(string? sid, string? q)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} ApplicationRateMethod() action called");
            BindSessionIdInViewBeg(sid);
            if (!string.IsNullOrWhiteSpace(q))
            {
                await BindApplicationDetailForUpdate(q);
            }

            ViewBag.IsBack = _mannerEstimationProtector.Protect(true.ToString());
            MannerEstimationStep26ViewModel? model = await _mannerEstimationLogic.GetMannerEstimationStep26();
            if (model == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in ApplicationRateMethod() action");
                return RedirectToDashboard();
            }
            ResetWarnings(model, true);
            model = await _mannerEstimationLogic.SetMannerEstimationStep26(model);
            BindMannerFarmNameAndIdOnNavigation(sid);
            return View(model);
        }

        [HttpPost("ApplicationRateMethod/{sessionId?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApplicationRateMethod([FromRoute] string? sessionId, MannerEstimationStep26ViewModel formData)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} : ApplicationRateMethod() post action called");
            MannerEstimationStep26ViewModel? model = await _mannerEstimationLogic.GetMannerEstimationStep26();
            if (model == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in ApplicationRateMethod() action");
                return RedirectToDashboard();
            }
            try
            {
                BindSessionIdInViewBeg(sessionId);
                AddErrorIfNull(formData.ApplicationRateMethod, _applicationRateMethodAction, Resource.MsgSelectAnOptionBeforeContinuing);
                BindMannerFarmNameAndIdOnNavigation(sessionId);

                if (!ModelState.IsValid)
                {
                    ViewBag.IsBack = _mannerEstimationProtector.Protect(true.ToString());
                    model.ApplicationRateMethod = formData.ApplicationRateMethod;
                    return View(_applicationRateMethodAction, model);
                }

                (bool flowControl, IActionResult value) = RedirectForApplicationRateMethod(formData, sessionId);
                if (!flowControl)
                {
                    await _mannerEstimationLogic.SetMannerEstimationStep26(formData);
                    return value;
                }
                Error? error = null;
                MannerEstimationViewModel? mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession();
                if (formData.ApplicationRateMethod == (int)NMP.Commons.Enums.ApplicationRate.UseDefaultApplicationRate)
                {
                    await BindStep28ForApplicationRateMethod();
                    model = await _mannerEstimationLogic.GetMannerEstimationStep26();

                    model.ApplicationRateMethod = formData.ApplicationRateMethod;
                    error = await GetDefaultNitrogenRate(model, error);
                    ResetWarnings(model, false);
                    var (updatingEstimateId, updatingApplicationId) = await GetUpdatingEstimationAndApplicationId(model.EncryptedMannerEstimateId, model.EncryptedMannerApplicationsId);
                    (model, error) = await NitrogenApplicationLimitWarningMessage(model, updatingEstimateId, updatingApplicationId);
                    bool hasAnyWarning = model.IsOrgManureNfieldLimitWarning || model.IsEndClosedPeriodFebruaryWarning || model.IsStartClosedPeriodEndFebWarning;
                    if (hasAnyWarning)
                    {
                        if (!model.IsWarningMsgNeedToShow)
                        {
                            model.IsWarningMsgNeedToShow = true;
                            model = await _mannerEstimationLogic.SetMannerEstimationStep26(model);

                            return View(model);
                        }
                    }
                    else
                    {
                        ResetWarnings(model, true);
                    }
                    model.IsWarningMsgNeedToShow = false;
                    model = await _mannerEstimationLogic.SetMannerEstimationStep26(model);

                    (bool isSuccess, IActionResult? action) = RedirectForSoilOrCropTypeChangeAppRateMethod(sessionId, mannerEstimationViewModel);
                    if (!isSuccess && action != null)
                    {
                        return action;
                    }
                    return RedirectAfterApplicationRateMethod(mannerEstimationViewModel, model, sessionId);
                }
                model = await _mannerEstimationLogic.SetMannerEstimationStep26(model);

                return RedirectAfterApplicationRateMethod(mannerEstimationViewModel, model, sessionId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "MannerEstimation  Controller : Exception in ApplicationRateMethod() post action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
                ViewBag.Error = ex.Message;
                return View(model);
            }
        }

        private async Task BindStep28ForApplicationRateMethod()
        {
            MannerEstimationStep28ViewModel? mannerEstimationStep28ViewModel = await _mannerEstimationLogic.GetMannerEstimationStep28();
            if (mannerEstimationStep28ViewModel != null)
            {
                mannerEstimationStep28ViewModel.AreaSpread = null;
                mannerEstimationStep28ViewModel.ManureQuantity = null;
                await _mannerEstimationLogic.SetMannerEstimationStep28(mannerEstimationStep28ViewModel);
            }
        }

        private (bool flowControl, IActionResult value) RedirectForSoilOrCropTypeChangeAppRateMethod(string sessionId, MannerEstimationViewModel? mannerEstimationViewModel)
        {
            if (mannerEstimationViewModel != null && !string.IsNullOrWhiteSpace(mannerEstimationViewModel.EncryptedSoilOrCropTypeChangeCounter))
            {
                if (mannerEstimationViewModel.MannerEstimationStep26.ArableGrassConversion && mannerEstimationViewModel.MannerEstimationStep23.ApplicationMethodCount > 1)
                {
                    return (flowControl: false, value: RedirectToAction(_incorporationMethodAction, new { sid = sessionId }));
                }
                return (flowControl: false, value: RedirectToAction(_conditionsAffectingNutrients, new { sid = sessionId }));
            }

            return (flowControl: true, value: null);
        }

        private IActionResult RedirectAfterApplicationRateMethod(MannerEstimationViewModel? mannerEstimationViewModel, MannerEstimationStep26ViewModel model, string sessionId)
        {
            return (!string.IsNullOrWhiteSpace(mannerEstimationViewModel?.EncryptedMannerEstimationId) && !model.IsManureTypeChange && !mannerEstimationViewModel.IsComingForAddNewApplication)
                ? RedirectToAction(_updateApplicationDataActionName, new { sid = sessionId })
                : RedirectToAction(_incorporationMethodAction, new { sid = sessionId });
        }

        private (bool flowControl, IActionResult value) RedirectForApplicationRateMethod(MannerEstimationStep26ViewModel model, string sid)
        {
            if (model.ApplicationRateMethod == (int)NMP.Commons.Enums.ApplicationRate.EnterAnApplicationRate)
            {
                return (flowControl: false, value: RedirectToAction("ManualApplicationRate", new { sid = sid }));
            }
            if (model.ApplicationRateMethod == (int)NMP.Commons.Enums.ApplicationRate.CalculateBasedOnAreaAndQuantity)
            {
                return (flowControl: false, value: RedirectToAction("AreaQuantity", new { sid = sid }));
            }

            return (flowControl: true, value: null);
        }

        private async Task<Error?> GetDefaultNitrogenRate(MannerEstimationStep26ViewModel model, Error? error)
        {
            if (!Functions.IsOtherManureType(model.ManureTypeId))
            {
                (ManureType? manureType, error) = await _mannerLogic.FetchManureTypeByManureTypeId(model.ManureTypeId.Value);

                if (error == null)
                {
                    model.ApplicationRate = model.CropTypeId == (int)NMP.Commons.Enums.CropTypes.Grass ? manureType.ApplicationRateGrass : manureType?.ApplicationRateArable;
                }
                else
                {
                    ViewBag.Error = error.Message;
                }
            }

            return error;
        }

        private static bool IsOtherManureType(int? manureId)
        {
            return manureId == (int)NMP.Commons.Enums.ManureTypes.OtherLiquidMaterials
                || manureId == (int)NMP.Commons.Enums.ManureTypes.OtherSolidMaterials;
        }
        [HttpGet("ManualApplicationRate/{sid?}")]
        public async Task<IActionResult> ManualApplicationRate(string? sid, string? q)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} ManualApplicationRate() action called");
            BindSessionIdInViewBeg(sid);
            if (!string.IsNullOrWhiteSpace(q))
            {
                await BindApplicationDetailForUpdate(q);
            }

            MannerEstimationStep27ViewModel? model = await _mannerEstimationLogic.GetMannerEstimationStep27();
            if (model == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in ManualApplicationRate() action");
                return RedirectToDashboard();
            }
            ResetWarnings(model, true);
            model = await _mannerEstimationLogic.SetMannerEstimationStep27(model);
            BindMannerFarmNameAndIdOnNavigation(sid);
            return View(model);
        }
        [HttpPost("ManualApplicationRate/{sessionId?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ManualApplicationRate([FromRoute] string? sessionId, MannerEstimationStep27ViewModel formData)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} : ManualApplicationRate() post action called");
            MannerEstimationStep27ViewModel? model = await _mannerEstimationLogic.GetMannerEstimationStep27();
            if (model == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in ManualApplicationRate() action");
                return RedirectToDashboard();
            }
            try
            {
                BindSessionIdInViewBeg(sessionId);
                AddErrorIfNull(formData.ApplicationRate, _applicationRateKey, string.Format(Resource.MsgEnterTheValueBeforeContinuing, Resource.lblApplicationRate));
                ValidateManualApplicationRate(formData);
                BindMannerFarmNameAndIdOnNavigation(sessionId);

                if (!ModelState.IsValid)
                {
                    model.ApplicationRate = formData.ApplicationRate;
                    return View(model);
                }

                if (model.ApplicationRate != formData.ApplicationRate)
                {
                    model.IsWarningMsgNeedToShow = false;
                }

                model.ApplicationRate = formData.ApplicationRate;
                ResetWarnings(model, false);

                var (updatingEstimateId, updatingApplicationId) = await GetUpdatingEstimationAndApplicationId(model.EncryptedMannerEstimateId, model.EncryptedMannerApplicationsId);

                (model, Error? error) = await NitrogenApplicationLimitWarningMessage(model, updatingEstimateId, updatingApplicationId);
                if (!string.IsNullOrWhiteSpace(error?.Message))
                {
                    ViewBag.Error = error.Message;
                    return View(model);
                }

                bool hasAnyWarning = model.IsOrgManureNfieldLimitWarning || model.IsEndClosedPeriodFebruaryWarning || model.IsStartClosedPeriodEndFebWarning;
                if (hasAnyWarning)
                {
                    if (!model.IsWarningMsgNeedToShow)
                    {
                        model.IsWarningMsgNeedToShow = true;
                        model = await _mannerEstimationLogic.SetMannerEstimationStep27(model);
                        return View(model);
                    }
                }
                else
                {
                    ResetWarnings(model, true);
                }
                model.IsWarningMsgNeedToShow = false;
                MannerEstimationStep28ViewModel mannerEstimationStep28ViewModel = await _mannerEstimationLogic.GetMannerEstimationStep28();
                if (mannerEstimationStep28ViewModel.AreaSpread != null)
                {
                    mannerEstimationStep28ViewModel.AreaSpread = null;
                }

                if (mannerEstimationStep28ViewModel.ManureQuantity != null)
                {
                    mannerEstimationStep28ViewModel.ManureQuantity = null;
                }
                await _mannerEstimationLogic.SetMannerEstimationStep28(mannerEstimationStep28ViewModel);
                model = await _mannerEstimationLogic.SetMannerEstimationStep27(model);

                MannerEstimationViewModel? mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession();

                (bool flowControl, IActionResult value) = RedirectForSoilOrCropTypeChangeManualAppRate(sessionId, mannerEstimationViewModel);
                if (!flowControl)
                {
                    return value;
                }

                return (!string.IsNullOrWhiteSpace(mannerEstimationViewModel?.EncryptedMannerEstimationId) && !mannerEstimationViewModel.IsComingForAddNewApplication && !model.IsManureTypeChange) ? RedirectToAction(_updateApplicationDataActionName, new { sid = sessionId }) : RedirectToAction(_incorporationMethodAction, new { sid = sessionId });
            }
            catch (Exception ex)
            {
                _logger.LogError(
    ex,
    "MannerEstimation Controller : Exception in ApplicationRateMethod({SessionId}) post action : {Message}, {StackTrace}",
    sessionId,
    ex.Message,
 ex.StackTrace);
                ViewBag.Error = ex.Message;
                return View(model);
            }
        }

        private (bool flowControl, IActionResult value) RedirectForSoilOrCropTypeChangeManualAppRate(string? sessionId, MannerEstimationViewModel? mannerEstimationViewModel)
        {
            if (mannerEstimationViewModel != null && !string.IsNullOrWhiteSpace(mannerEstimationViewModel.EncryptedSoilOrCropTypeChangeCounter))
            {
                if (mannerEstimationViewModel.MannerEstimationStep27.ArableGrassConversion && mannerEstimationViewModel.MannerEstimationStep23.ApplicationMethodCount > 1)
                {
                    return (flowControl: false, value: RedirectToAction(_incorporationMethodAction, new { sid = sessionId }));
                }
                return (flowControl: false, value: RedirectToAction(_conditionsAffectingNutrients, new { sid = sessionId }));
            }

            return (flowControl: true, value: null);
        }

        private void ValidateManualApplicationRate(MannerEstimationStep27ViewModel formData)
        {
            if (formData.ApplicationRate != null)
            {
                if (formData.ApplicationRate < 0)
                    ModelState.AddModelError(_applicationRateKey, Resource.MsgEnterANumberWhichIsGreaterThanZero);

                if (formData.ApplicationRate > 250)
                    ModelState.AddModelError(_applicationRateKey, Resource.MsgForApplicationRate);
                if (formData.ApplicationRate != Math.Round(formData.ApplicationRate.Value, 1))
                {
                    ModelState.AddModelError(_applicationRateKey, Resource.MsgForApplicationRate);
                }
            }
        }

        private static void ResetWarnings(MannerEstimationNWarningViewModel model, bool isWarningMsgNeedToShowReset)
        {
            if (isWarningMsgNeedToShowReset)
            {
                model.IsWarningMsgNeedToShow = false;
            }

            model.IsOrgManureNfieldLimitWarning = false;
            model.IsEndClosedPeriodFebruaryWarning = false;
            model.IsStartClosedPeriodEndFebWarning = false;
        }
        [HttpGet("AreaQuantity/{sid?}")]
        public async Task<IActionResult> AreaQuantity(string? sid, string? q)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} AreaQuantity() action called");
            BindSessionIdInViewBeg(sid);
            if (!string.IsNullOrWhiteSpace(q))
            {
                await BindApplicationDetailForUpdate(q);
            }

            MannerEstimationStep28ViewModel? model = await _mannerEstimationLogic.GetMannerEstimationStep28();
            if (model == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in AreaQuantity() action");
                return RedirectToDashboard();
            }
            ResetWarnings(model, true);
            model = await _mannerEstimationLogic.SetMannerEstimationStep28(model);
            BindMannerFarmNameAndIdOnNavigation(sid);
            return View(model);
        }

        [HttpPost("AreaQuantity/{sessionId?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AreaQuantity([FromRoute] string? sessionId, MannerEstimationStep28ViewModel formData)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} : AreaQuantity() post action called");
            MannerEstimationStep28ViewModel? model = await _mannerEstimationLogic.GetMannerEstimationStep28();
            if (model == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in AreaQuanity() action");
                return RedirectToDashboard();
            }
            try
            {
                BindSessionIdInViewBeg(sessionId);
                AddErrorIfNull(formData.AreaSpread, "AreaSpread", string.Format(Resource.MsgEnterAValidArea, Resource.lblArea));
                AddErrorIfNull(formData.ManureQuantity, "ManureQuantity", string.Format(Resource.MsgEnterAValidQuantity, Resource.lblQuantity));
                ValidateAreaQuantity(formData);
                BindMannerFarmNameAndIdOnNavigation(sessionId);

                if (!ModelState.IsValid)
                {
                    model.AreaSpread = formData.AreaSpread;
                    model.ManureQuantity = formData.ManureQuantity;
                    return View("AreaQuantity", model);
                }
                formData.ApplicationRate = Math.Round((formData.ManureQuantity.Value / formData.AreaSpread.Value), 2);

                model.AreaSpread = formData.AreaSpread;
                model.ManureQuantity = formData.ManureQuantity;
                if (model.ManureQuantity != formData.ManureQuantity || model.AreaSpread != formData.AreaSpread)
                {
                    model.IsWarningMsgNeedToShow = false;
                }

                model.ApplicationRate = formData.ApplicationRate;
                ResetWarnings(model, false);

                var (updatingEstimateId, updatingApplicationId) = await GetUpdatingEstimationAndApplicationId(model.EncryptedMannerEstimateId, model.EncryptedMannerApplicationsId);

                (model, Error? error) = await NitrogenApplicationLimitWarningMessage(model, updatingEstimateId, updatingApplicationId);
                if (!string.IsNullOrWhiteSpace(error?.Message))
                {
                    ViewBag.Error = error.Message;
                    return View(model);
                }

                bool hasAnyWarning = model.IsOrgManureNfieldLimitWarning || model.IsEndClosedPeriodFebruaryWarning || model.IsStartClosedPeriodEndFebWarning;
                if (hasAnyWarning)
                {
                    if (!model.IsWarningMsgNeedToShow)
                    {
                        model.IsWarningMsgNeedToShow = true;
                        model = await _mannerEstimationLogic.SetMannerEstimationStep28(model);

                        return View(model);
                    }
                }
                else
                {
                    ResetWarnings(model, true);
                }
                model.IsWarningMsgNeedToShow = false;
                model = await _mannerEstimationLogic.SetMannerEstimationStep28(model);

                MannerEstimationViewModel? mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession();
                (bool flowControl, IActionResult value) = RedirectForSoilOrCropTypeChangeAreaOrQuantity(sessionId, mannerEstimationViewModel);
                if (!flowControl)
                {
                    return value;
                }
                return (!string.IsNullOrWhiteSpace(mannerEstimationViewModel?.EncryptedMannerEstimationId) && !mannerEstimationViewModel.IsComingForAddNewApplication && !model.IsManureTypeChange) ? RedirectToAction(_updateApplicationDataActionName, new { sid = sessionId }) : RedirectToAction(_incorporationMethodAction, new { sid = sessionId });

            }
            catch (Exception ex)
            {

                _logger.LogError(
    ex,
    "MannerEstimation Controller : Exception in AreaQuantity({SessionId}) post action : {Message}, {StackTrace}",
    sessionId,
    ex.Message,
 ex.StackTrace);
                ViewBag.Error = ex.Message;
                return View(model);
            }
        }

        private (bool flowControl, IActionResult value) RedirectForSoilOrCropTypeChangeAreaOrQuantity(string? sessionId, MannerEstimationViewModel? mannerEstimationViewModel)
        {
            if (mannerEstimationViewModel != null && !string.IsNullOrWhiteSpace(mannerEstimationViewModel.EncryptedSoilOrCropTypeChangeCounter))
            {
                if (mannerEstimationViewModel.MannerEstimationStep28.ArableGrassConversion)
                {
                    return (flowControl: false, value: RedirectToAction(_incorporationMethodAction, new { sid = sessionId }));
                }
                return (flowControl: false, value: RedirectToAction(_conditionsAffectingNutrients, new { sid = sessionId }));
            }

            return (flowControl: true, value: null);
        }

        private void ValidateAreaQuantity(MannerEstimationStep28ViewModel model)
        {
            ValidateArea(model);
            ValidateQuantity();

            ValidateAreaRules(model);
            ValidateQuantityRules(model);
            if (model.AreaSpread > 0 && model.ManureQuantity > 0)
            {
                model.ApplicationRate = Math.Round(model.ManureQuantity.Value / model.AreaSpread.Value, 2);

                if (model.ApplicationRate <= 0 || model.ApplicationRate > 250)
                {
                    ModelState.AddModelError(_quantityKey, Resource.MsgCalculateApplicationRateMustNotBeGreaterThanTwoFifty);
                }
            }
        }



        private void ValidateArea(MannerEstimationStep28ViewModel model)
        {
            if (!ModelState.TryGetValue(_areaKey, out var state))
                return;

            var rawValue = state.RawValue?.ToString();
            var firstError = state.Errors.FirstOrDefault()?.ErrorMessage;

            if (string.IsNullOrEmpty(rawValue))
                return;

            // Max 10 digits (integer part)
            if (rawValue.Split('.')[0].Length > 10)
            {

                ModelState.AddModelError(_areaKey,
                    string.Format(Resource.lblValueMustNotExeedXDigit, Resource.lblArea, 10));
                return;
            }

            // Max 2 decimal places
            if (model.AreaSpread.HasValue && Math.Round(model.AreaSpread.Value, 2) != model.AreaSpread.Value)
            {
                ModelState.AddModelError(_areaKey,
                     string.Format(Resource.lblFarmAreaCanHaveOnlyTwoDecimalPlace, Resource.lblArea.ToLower()));
                return;
            }

            var expectedError = string.Format(Resource.lblEnterNumericValue, rawValue, Resource.lblAreas);

            if (!string.IsNullOrEmpty(firstError) && firstError.Equals(expectedError))
            {
                state.Errors.Clear();
                state.Errors.Add(string.Format(Resource.MsgEnterDataOnlyInNumber, Resource.lblArea));
            }
        }


        private void ValidateQuantity()
        {
            if (!ModelState.TryGetValue(_quantityKey, out var state))
            {
                return;
            }
            var firstError = state.Errors.FirstOrDefault()?.ErrorMessage;
            var rawValue = state.RawValue?.ToString();

            if (string.IsNullOrWhiteSpace(rawValue))
            {
                return;
            }


            const int maxLength = 10;

            if (rawValue.Length > maxLength)
            {
                ModelState.AddModelError(
                    _quantityKey,
                    string.Format(
                        Resource.lblValueMustNotExeedXDigit,
                        Resource.lblQuantity,
                        maxLength));
            }
            var expectedError = string.Format(Resource.lblEnterNumericValue, rawValue, Resource.lblManureQuantity);

            if (!string.IsNullOrEmpty(firstError) && firstError.Equals(expectedError))
            {
                state.Errors.Clear();
                state.Errors.Add(Resource.MsgIfUserEnterDecimalValueInRainfall);
            }
        }


        private void ValidateAreaRules(MannerEstimationStep28ViewModel model)
        {
            if (!model.AreaSpread.HasValue)
                return;

            if (model.AreaSpread == 0)
                ModelState.AddModelError(_areaKey, Resource.MsgAreaMustBeGreaterThanZero);

            if (model.AreaSpread < 0)
                ModelState.AddModelError(_areaKey, Resource.MsgEnterANumberWhichIsGreaterThanZero);

            if (model.AreaSpread != Math.Round(model.AreaSpread.Value, 2))
            {
                ModelState.AddModelError(_areaKey, string.Format(Resource.MsgEnterAnPropertyOnlyTwoDecimal, Resource.lblAreas));
            }
        }


        private void ValidateQuantityRules(MannerEstimationStep28ViewModel model)
        {
            if (!model.ManureQuantity.HasValue)
                return;

            if (model.ManureQuantity < 0)
                ModelState.AddModelError(_quantityKey, Resource.MsgEnterANumberWhichIsGreaterThanZero);

        }

        [HttpGet("CopyEstimate/{sid?}")]
        public async Task<IActionResult> CopyEstimate(string? sid)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog}  CopyEstimate() action called");


            MannerEstimationStep21ViewModel? model = _mannerEstimationLogic.GetMannerEstimationStep21();
            try
            {
                if (model == null)
                {
                    _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in CopyEstimate() action");
                    return RedirectToDashboard();
                }
                bool isEstimateExist = false;
                Guid organisationId = GetOrganisationId();
                var (estimations, error) = await _mannerEstimationLogic.FetchMannerEstimationsList(organisationId);

                if (string.IsNullOrWhiteSpace(error?.Message))
                {
                    isEstimateExist = estimations.Count > 0;
                }

                BindSessionIdInViewBeg(sid);
                if (isEstimateExist)
                {
                    return View(model);
                }
                else
                {
                    return RedirectToAction("CopyExistingFarmAndFieldDetails", new { sid = sid });
                }

            }
            catch (HttpRequestException hre)
            {
                _logger.LogError(hre, $"{_mannerEstimationControllerForLog}  HttpRequestException in CopyEstimate() action");
                return Functions.RedirectToErrorHandler((int)(hre.StatusCode ?? HttpStatusCode.InternalServerError));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{_mannerEstimationControllerForLog}  Exception in CopyEstimate() action");
                return Functions.RedirectToErrorHandler((int)HttpStatusCode.InternalServerError);
            }
        }


        [HttpPost("CopyEstimate/{sessionId?}")]
        [ValidateAntiForgeryToken]
        public IActionResult CopyEstimate([FromRoute] string? sessionId, MannerEstimationStep21ViewModel model)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog}  CopyEstimate() post action called");

            try
            {
                if (model.IsCopyEstimate == null)
                {
                    ModelState.AddModelError("IsCopyEstimate", Resource.MsgSelectAnOptionBeforeContinuing);
                }

                BindSessionIdInViewBeg(sessionId);
                if (!ModelState.IsValid)
                {
                    model = _mannerEstimationLogic.GetMannerEstimationStep21();
                    if (model == null)
                    {
                        _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in CopyEstimate() action");
                        return RedirectToDashboard();
                    }
                    return View("CopyEstimate", model);
                }

                model = _mannerEstimationLogic.SetMannerEstimationStep21(model);
                if (model == null)
                {
                    _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in CopyEstimate() action");
                    return RedirectToDashboard();
                }
                if (!model.IsCopyEstimate.Value)
                {
                    return RedirectToAction("Name", new { sid = sessionId });
                }

                return RedirectToAction("CopyFromEstimates", new { sid = sessionId });
            }
            catch (HttpRequestException hre)
            {
                _logger.LogError(hre, $"{_mannerEstimationControllerForLog}  HttpRequestException in CopyEstimate() action");
                return Functions.RedirectToErrorHandler((int)(hre.StatusCode ?? HttpStatusCode.InternalServerError));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{_mannerEstimationControllerForLog}  Exception in CopyEstimate() post action");
                return Functions.RedirectToErrorHandler((int)HttpStatusCode.InternalServerError);
            }

        }

        [HttpGet("CopyFromEstimates/{sid?}")]
        public async Task<IActionResult> CopyFromEstimates(string? sid)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog}  CopyFromEstimates() action called");


            MannerEstimationStep22ViewModel? model = _mannerEstimationLogic.GetMannerEstimationStep22();
            try
            {
                if (model == null)
                {
                    _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in CopyFromEstimates() action");
                    return RedirectToDashboard();
                }
                BindSessionIdInViewBeg(sid);
                await LoadMannerEstimations();
                return View(model);
            }
            catch (HttpRequestException hre)
            {
                _logger.LogError(hre, $"{_mannerEstimationControllerForLog}  HttpRequestException in CopyFromEstimates() action");
                return Functions.RedirectToErrorHandler((int)(hre.StatusCode ?? HttpStatusCode.InternalServerError));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{_mannerEstimationControllerForLog}  Exception in CopyFromEstimates() action");
                return Functions.RedirectToErrorHandler((int)HttpStatusCode.InternalServerError);
            }
        }

        [HttpPost("CopyFromEstimates/{sessionId?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CopyFromEstimates([FromRoute] string? sessionId, MannerEstimationStep22ViewModel model)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog}  CopyFromEstimates() post action called");

            try
            {
                BindSessionIdInViewBeg(sessionId);
                if (model.MannerEstimationId == null)
                {
                    ModelState.AddModelError("MannerEstimationId", Resource.MsgSelectAnEstimateToContinue);
                }

                if (!ModelState.IsValid)
                {
                    model = _mannerEstimationLogic.GetMannerEstimationStep22();
                    if (model == null)
                    {
                        _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in CopyFromEstimates() action");
                        return RedirectToDashboard();
                    }
                    await LoadMannerEstimations();
                    return View("CopyFromEstimates", model);
                }

                model = _mannerEstimationLogic.SetMannerEstimationStep22(model);
                if (model == null)
                {
                    _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in CopyFromEstimates() action");
                    return RedirectToDashboard();
                }
                //call copy api to copy the selected estimate to current estimate


                return model.IsCheckAnswer ? RedirectToAction(_updateFieldOrCropDataActionName, new { sid = sessionId }) : RedirectToAction("Name", new { sid = sessionId });
            }
            catch (HttpRequestException hre)
            {
                _logger.LogError(hre, $"{_mannerEstimationControllerForLog}  HttpRequestException in CopyFromEstimates() action");
                return Functions.RedirectToErrorHandler((int)(hre.StatusCode ?? HttpStatusCode.InternalServerError));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{_mannerEstimationControllerForLog}  Exception in CopyFromEstimates() post action");
                return Functions.RedirectToErrorHandler((int)HttpStatusCode.InternalServerError);
            }

        }


        [HttpGet("MannerEstimationResult")]
        public async Task<IActionResult> MannerEstimationResult(string? q, string? r, string? s, string? sid)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog}  MannerEstimationResult() action called");
            if (!string.IsNullOrWhiteSpace(q))
            {
                ViewBag.EncryptedEstimateId = q;
                ViewBag.EncryptedIsAddOtherApplication = _mannerEstimationProtector.Protect(Resource.lblTrue);
                int estimateId = Convert.ToInt32(_mannerEstimationProtector.Unprotect(q));
                (MannerEstimationResultResponse? mannerEstimationResultResponse, Error? error) = await _mannerEstimationLogic.FetchMannerApplicationResultById(estimateId);
                if (!string.IsNullOrWhiteSpace(error?.Message))
                {
                    TempData[_mannerEstimationResultErrorKey] = error.Message;
                    return RedirectToAction(_mannerHubPageAction, new { sid = sid });
                }
                ViewBag.MannerFarmName = mannerEstimationResultResponse.MannerFarm.Name;
                ViewBag.MannerFarmId = _mannerEstimationProtector.Protect(mannerEstimationResultResponse.MannerFarm.ID.ToString());
                await BindViewBegForMannerEstimationResult(mannerEstimationResultResponse, sid);
            }
            if (!string.IsNullOrWhiteSpace(r))
            {
                ViewBag.Success = _mannerEstimationProtector.Unprotect(r);
            }
            if (!string.IsNullOrWhiteSpace(s))
            {
                ViewBag.SuccessForTab = _mannerEstimationProtector.Unprotect(s);
            }

            return View();
        }


        private async Task BindViewBegForMannerEstimationResult(MannerEstimationResultResponse? mannerEstimationResultResponse, string sid)
        {
            int nitrogenValue = mannerEstimationResultResponse.MannerEstimationApplication.Sum(x => x.NitrogenValue);
            int p2O5Value = mannerEstimationResultResponse.MannerEstimationApplication.Sum(x => x.PhosphateValue);
            int potashValue = mannerEstimationResultResponse.MannerEstimationApplication.Sum(x => x.PotashValue);
            ViewBag.TotalValue = nitrogenValue + p2O5Value + potashValue;

            ViewBag.LastUpdatedOn = mannerEstimationResultResponse.LastUpdatedOn;
            mannerEstimationResultResponse.MannerEstimationApplication.ForEach(x => x.EncryptedApplicationId = _mannerEstimationProtector.Protect(x.ID.ToString()));
            ViewBag.MannerEstimations = mannerEstimationResultResponse;
            List<CropTypeResponse> cropTypeList = await _fieldLogic.FetchAllCropTypes();
            int cropGroupId = cropTypeList.FirstOrDefault(x => x.CropTypeId == mannerEstimationResultResponse.MannerEstimation.CropTypeID.Value)?.CropGroupId ?? 0;
            ViewBag.CropGroup = await _fieldLogic.FetchCropGroupById(cropGroupId);
            int count = 0;
            foreach (var application in mannerEstimationResultResponse.MannerEstimationApplication)
            {
                count++;
                (ManureType? manure, _) = await _mannerLogic.FetchManureTypeByManureTypeId(application.ManureTypeID.Value);
                if (manure != null)
                {
                    int manureGroupId = manure.ManureGroupId ?? 0;
                    application.ManureGroup = (await _mannerLogic.FetchManureGroupById(manureGroupId)).Item1.Name;
                    bool isManureLiquid = await _mannerEstimationLogic.FetchIsManureLiquid(application.ManureTypeID.Value);
                    application.IsManureTypeLiquid = isManureLiquid;
                    string manureUnit = isManureLiquid ? Resource.lblMeterCubePerHa : Resource.lblTonnesPerHectare;
                    TempData[$"ApplicationDefaultValues{count}"] = await _mannerEstimationLogic.FetchDefaultNutrientValue(application.ManureTypeID.Value, application);
                    await BindTempDataForMannerestimationResultPage(mannerEstimationResultResponse, count, application, manureUnit);
                }
            }
            Country? country = await _mannerLogic.FetchCountryById(mannerEstimationResultResponse.MannerFarm?.CountryID ?? 0);
            if (country != null)
            {
                ViewBag.CountryName = country.Name;
            }
            string encryptedMannerFarmId = _mannerEstimationProtector.Protect(mannerEstimationResultResponse.MannerFarm.ID.ToString());
            ViewBag.EncryptedMannerFarmId = encryptedMannerFarmId;
            ViewBag.EncryptedNitrogenId =
    _mannerEstimationProtector.Protect(((int)NMP.Commons.Enums.MannerNutrients.Nitrogen).ToString());

            ViewBag.EncryptedPhosphateId =
                _mannerEstimationProtector.Protect(((int)NMP.Commons.Enums.MannerNutrients.Phosphorus).ToString());

            ViewBag.EncryptedPotashId =
                _mannerEstimationProtector.Protect(((int)NMP.Commons.Enums.MannerNutrients.Potassium).ToString());

            ViewBag.TopSoilAction = _mannerEstimationProtector.Protect(_topSoilKey);
            ViewBag.SubSoilAction = _mannerEstimationProtector.Protect(_subSoilKey);
            ViewBag.CropGroupAction = _mannerEstimationProtector.Protect(_cropGroupKey);
            ViewBag.CropTypeAction = _mannerEstimationProtector.Protect(_cropTypeKey);
            ViewBag.SowingDateAction = _mannerEstimationProtector.Protect(_sowingDate);



            ViewBag.SessionId = sid;
            ViewBag.ManureGroupAction = _mannerEstimationProtector.Protect(_manureGroupKey);
            ViewBag.RemoveMannerEstimateApplicationAction = _mannerEstimationProtector.Protect("RemoveMannerEstimateApplication");
            ViewBag.NameAction = _mannerEstimationProtector.Protect(_nameKey);
            MannerEstimationViewModel? mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession(sid);
            if (mannerEstimationViewModel != null)
            {
                mannerEstimationViewModel.EncryptedSoilOrCropTypeChangeCounter = null;
                mannerEstimationViewModel.SoilOrCropTypeChangeCounter = null;
                mannerEstimationViewModel.IsTopSoilChange = false;
                mannerEstimationViewModel.SoilTypeOrCropTypeChangeMannerEstimationApplication = null;
                mannerEstimationViewModel.IsCropTypeChange = false;
                mannerEstimationViewModel.OldCropTypeId = null;
                mannerEstimationViewModel.IsComingForAddNewApplication = false;
                mannerEstimationViewModel.IsCopyEstimate = false;
                mannerEstimationViewModel.IsFarmOrganic = false;
                mannerEstimationViewModel.IsNewEstimate = false;
                mannerEstimationViewModel.IsCropGroupChange = false;
                _mannerEstimationLogic.SetMannerEstimationToSession(mannerEstimationViewModel);
            }
        }

        private async Task BindTempDataForMannerestimationResultPage(MannerEstimationResultResponse mannerEstimationResultResponse, int count, MannerEstimationApplicationDetailsViewModel application, string manureUnit)
        {
            if (application.AreaSpread != null && application.ManureQuantity != null)
            {
                TempData[$"ApplicationRateOption{count}"] = Resource.lblCalculateBasedOnTheAreaAndQuantity;
            }
            else
            {
                (bool isDefaultRate, int defaultRate) = await _mannerEstimationLogic.FetchApplicationRateOptionValue(application.ManureTypeID.Value, application, mannerEstimationResultResponse.MannerEstimation);
                if (isDefaultRate)
                {
                    TempData[$"ApplicationRateOption{count}"] = string.Format(Resource.lblUseTypicalApplicationRate, defaultRate, manureUnit);
                }
                else
                {
                    TempData[$"ApplicationRateOption{count}"] = string.Format(Resource.lblEnterAnApplicationRate, manureUnit);
                }
            }
        }
        private async Task LoadMannerEstimations()
        {
            Guid organisationId = GetOrganisationId();
            var (mannerEstimations, error) = await _mannerEstimationLogic.FetchMannerEstimationsList(organisationId);

            if (!string.IsNullOrWhiteSpace(error?.Message))
            {
                return;
            }

            foreach (var estimation in mannerEstimations)
            {
                estimation.MannerFarm.Name = string.Format(Resource.lblEstimationForFarm, estimation.MannerEstimation.Name, estimation.MannerFarm.Name);
            }

            ViewBag.MannerEstimations = mannerEstimations.OrderBy(x => x.MannerEstimation.Name);
        }
        private async Task<(List<IncorporationMethodResponse>, Error?)> BindViewBegForIncorporationMethod(MannerEstimationStep29ViewModel model)
        {
            string applicableFor = model.CropGroupId == (int)NMP.Commons.Enums.CropGroup.Grass ? Resource.lblG : Resource.lblA;
            if (model.ApplicationMethodId == (int)NMP.Commons.Enums.ApplicationMethod.ShallowInjection57cm ||
                model.ApplicationMethodId == (int)NMP.Commons.Enums.ApplicationMethod.DeepInjection2530cm)
            {
                applicableFor = Resource.lblNull;
            }
            (List<IncorporationMethodResponse> incorporationMethods, Error? error) = await _mannerLogic.FetchIncorporationMethodsByApplicationId(model.ApplicationMethodId.Value, applicableFor);
            if (incorporationMethods != null)
            {
                ViewBag.IncorporationMethod = incorporationMethods.OrderBy(i => i.SortOrder).ToList();
            }
            return (incorporationMethods, error);
        }
        [HttpGet("IncorporationMethod/{sid?}")]
        public async Task<IActionResult> IncorporationMethod(string? sid, string? q)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} IncorporationMethod() action called");
            BindSessionIdInViewBeg(sid);
            if (!string.IsNullOrWhiteSpace(q))
            {
                await BindApplicationDetailForUpdate(q);
            }

            MannerEstimationStep29ViewModel? model = _mannerEstimationLogic.GetMannerEstimationStep29();
            if (model == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in IncorporationMethod() action");
                return RedirectToDashboard();
            }
            _mannerEstimationLogic.SetMannerEstimationStep29(model);
            BindMannerFarmNameAndIdOnNavigation(sid);
            (List<IncorporationMethodResponse> incorporationMethods, Error? error) = await BindViewBegForIncorporationMethod(model);
            if (error != null)
            {
                TempData["ApplicationRateMethodError"] = error.Message;
                return RedirectToAction(_applicationRateMethodAction, new { sid = sid });
            }
            if (incorporationMethods.Count == 1)
            {
                model.IncorporationMethodId = incorporationMethods[0].ID;
                _mannerEstimationLogic.SetMannerEstimationStep29(model);
                return RedirectToAction("IncorporationDelay", new { sid = sid });
            }
            _mannerEstimationLogic.SetMannerEstimationStep29(model);

            return View(model);
        }

        [HttpPost("IncorporationMethod/{sessionId?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> IncorporationMethod([FromRoute] string? sessionId, MannerEstimationStep29ViewModel model)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog}  IncorporationMethod() post action called");
            try
            {
                BindSessionIdInViewBeg(sessionId);
                BindMannerFarmNameAndIdOnNavigation(sessionId);
                if (!model.IncorporationMethodId.HasValue)
                {
                    ModelState.AddModelError("IncorporationMethodId", Resource.MsgSelectAnOptionBeforeContinuing);
                }

                if (!ModelState.IsValid)
                {
                    model = _mannerEstimationLogic.GetMannerEstimationStep29();
                    if (model == null)
                    {
                        _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in IncorporationMethod() action");
                        return RedirectToDashboard();
                    }
                    (_, Error? error) = await BindViewBegForIncorporationMethod(model);
                    if (error != null)
                    {
                        TempData["IncorporationMethodError"] = error.Message;
                    }
                    return View(model);
                }

                model = _mannerEstimationLogic.SetMannerEstimationStep29(model);
                if (model == null)
                {
                    _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in IncorporationMethod() action");
                    return RedirectToDashboard();
                }
                MannerEstimationViewModel? mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession();
                return (!string.IsNullOrWhiteSpace(mannerEstimationViewModel?.EncryptedMannerEstimationId) && !mannerEstimationViewModel.IsComingForAddNewApplication && !model.IsManureTypeChange && !model.IsIncorporationMethodChange && string.IsNullOrWhiteSpace(mannerEstimationViewModel.EncryptedSoilOrCropTypeChangeCounter)) ? RedirectToAction(_updateApplicationDataActionName, new { sid = sessionId }) : RedirectToAction("IncorporationDelay", new { sid = sessionId });
            }
            catch (HttpRequestException hre)
            {
                _logger.LogError(hre, $"{_mannerEstimationControllerForLog}  HttpRequestException in IncorporationMethod() action");
                return Functions.RedirectToErrorHandler((int)(hre.StatusCode ?? HttpStatusCode.InternalServerError));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{_mannerEstimationControllerForLog}  Exception in IncorporationMethod() post action");
                return Functions.RedirectToErrorHandler((int)HttpStatusCode.InternalServerError);
            }

        }
        private async Task<(List<IncorprationDelaysResponse>, Error?)> BindViewBegForIncorporationDelay(MannerEstimationStep30ViewModel model)
        {
            (ManureType? manureType, Error? error) = await _mannerLogic.FetchManureTypeByManureTypeId(model.ManureTypeId.Value);
            bool isLiquid = manureType?.IsLiquid ?? false;
            string applicableFor = isLiquid ? Resource.lblL : Resource.lblS;
            if (manureType?.Id == (int)NMP.Commons.Enums.ManureTypes.PoultryManure)
            {
                applicableFor = Resource.lblP;
            }

            if (model.ManureTypeId == (int)NMP.Commons.Enums.ManureTypes.OtherLiquidMaterials ||
                model.ManureTypeId == (int)NMP.Commons.Enums.ManureTypes.OtherSolidMaterials)
            {
                if (model.ManureTypeId == (int)NMP.Commons.Enums.ManureTypes.OtherLiquidMaterials)
                {
                    applicableFor = Resource.lblL;
                }
                else
                {
                    applicableFor = Resource.lblS;
                }
            }
            if (model.IncorporationMethodId == (int)NMP.Commons.Enums.IncorporationMethod.NotIncorporated ||
                model.IncorporationMethodId == (int)NMP.Commons.Enums.IncorporationMethod.ShallowInjection ||
                model.IncorporationMethodId == (int)NMP.Commons.Enums.IncorporationMethod.DeepInjection)
            {
                applicableFor = Resource.lblNull;
            }
            (List<IncorprationDelaysResponse> incorporationDelaysList, error) = await _mannerLogic.FetchIncorporationDelaysByMethodIdAndApplicableFor(model.IncorporationMethodId ?? 0, applicableFor);
            if (error == null && incorporationDelaysList.Count > 0)
            {
                ViewBag.IncorporationDelaysList = incorporationDelaysList;
            }
            return (incorporationDelaysList, error);
        }
        [HttpGet("IncorporationDelay/{sid?}")]
        public async Task<IActionResult> IncorporationDelay(string? sid, string? q)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} IncorporationDelay() action called");
            BindSessionIdInViewBeg(sid);
            if (!string.IsNullOrWhiteSpace(q))
            {
                await BindApplicationDetailForUpdate(q);
            }

            MannerEstimationStep30ViewModel? model = _mannerEstimationLogic.GetMannerEstimationStep30();
            if (model == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in IncorporationDelay() action");
                return RedirectToDashboard();
            }
            _mannerEstimationLogic.SetMannerEstimationStep30(model);
            BindMannerFarmNameAndIdOnNavigation(sid);
            (List<IncorprationDelaysResponse> incorporationDelaysList, Error? error) = await BindViewBegForIncorporationDelay(model);
            if (error != null)
            {
                TempData["IncorporationMethodError"] = error.Message;
                return RedirectToAction(_incorporationMethodAction, new { sid = sid });
            }
            if (incorporationDelaysList.Count == 1)
            {
                model.IncorporationDelayId = incorporationDelaysList[0].ID;
                model = _mannerEstimationLogic.SetMannerEstimationStep30(model);
                MannerEstimationViewModel? mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession();
                return (!string.IsNullOrWhiteSpace(mannerEstimationViewModel?.EncryptedMannerEstimationId) && !mannerEstimationViewModel.IsComingForAddNewApplication && !model.IsManureTypeChange && string.IsNullOrWhiteSpace(mannerEstimationViewModel.EncryptedSoilOrCropTypeChangeCounter)) ? RedirectToAction(_updateApplicationDataActionName, new { sid = sid }) : RedirectToAction(_conditionsAffectingNutrients, new { sid = sid });
            }
            _mannerEstimationLogic.SetMannerEstimationStep30(model);
            return View(model);
        }

        [HttpPost("IncorporationDelay/{sessionId?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> IncorporationDelay([FromRoute] string? sessionId, MannerEstimationStep30ViewModel model)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog}  IncorporationDelay() post action called");
            try
            {
                BindSessionIdInViewBeg(sessionId);
                BindMannerFarmNameAndIdOnNavigation(sessionId);
                if (!model.IncorporationDelayId.HasValue)
                {
                    ModelState.AddModelError("IncorporationDelayId", Resource.MsgSelectAnOptionBeforeContinuing);
                }

                if (!ModelState.IsValid)
                {
                    model = _mannerEstimationLogic.GetMannerEstimationStep30();
                    if (model == null)
                    {
                        _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in IncorporationDelay() action");
                        return RedirectToDashboard();
                    }
                    (_, Error? error) = await BindViewBegForIncorporationDelay(model);
                    if (error != null)
                    {
                        TempData["IncorporationDelayError"] = error.Message;
                    }
                    return View(model);
                }

                model = _mannerEstimationLogic.SetMannerEstimationStep30(model);
                if (model == null)
                {
                    _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in IncorporationDelay() action");
                    return RedirectToDashboard();
                }
                MannerEstimationViewModel? mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession();
                return (!string.IsNullOrWhiteSpace(mannerEstimationViewModel?.EncryptedMannerEstimationId) && !mannerEstimationViewModel.IsComingForAddNewApplication && !model.IsManureTypeChange && string.IsNullOrWhiteSpace(mannerEstimationViewModel.EncryptedSoilOrCropTypeChangeCounter)) ? RedirectToAction(_updateApplicationDataActionName, new { sid = sessionId }) : RedirectToAction(_conditionsAffectingNutrients, new { sid = sessionId });
            }
            catch (HttpRequestException hre)
            {
                _logger.LogError(hre, "MannerEstimation  Controller :   HttpRequestException in IncorporationDelay() action : {Message} {StackTrace}", hre.Message, hre.StackTrace);
                return Functions.RedirectToErrorHandler((int)(hre.StatusCode ?? HttpStatusCode.InternalServerError));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "MannerEstimation  Controller :   Exception in IncorporationDelay() post action : {Message} {StackTrace}", ex.Message, ex.StackTrace);
                return Functions.RedirectToErrorHandler((int)HttpStatusCode.InternalServerError);
            }

        }

        private void BindSessionIdInViewBeg(string? sid)
        {
            if (!string.IsNullOrWhiteSpace(sid))
            {
                ViewBag.SessionId = sid;
            }
        }
        [HttpGet("Name/{sid?}")]
        public async Task<IActionResult> Name(string? sid, string? q, string? r, string? s)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} Name() action called");
            if (!string.IsNullOrWhiteSpace(q))
            {
                await BindFarmFieldOrCropDataUpdate(q);
            }
            BindSessionIdInViewBeg(sid);

            MannerEstimationStep31ViewModel? model = _mannerEstimationLogic.GetMannerEstimationStep31();
            if (model == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in Name() action");
                return RedirectToDashboard();
            }
            if (!string.IsNullOrWhiteSpace(s))
            {
                model.IsAnyFarmExist = Convert.ToBoolean(_mannerEstimationProtector.Unprotect(s));
                model = _mannerEstimationLogic.SetMannerEstimationStep31(model);
            }
            if (!string.IsNullOrWhiteSpace(r))
            {
                model.EncryptedMannerEstimationId = r;
                model.MannerEstimationId = Convert.ToInt32(_mannerEstimationProtector.Unprotect(r));
                model.IsCopyEstimate = true;
                model = _mannerEstimationLogic.SetMannerEstimationStep31(model);
            }
            ViewBag.IsBack = _mannerEstimationProtector.Protect(Resource.lblTrue);
            BindMannerFarmNameAndIdOnNavigation(sid);
            return View(model);
        }


        [HttpPost("Name/{sessionId?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Name([FromRoute] string? sessionId, MannerEstimationStep31ViewModel model)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} FarmName() post action called");
            ViewBag.IsBack = _mannerEstimationProtector.Protect(Resource.lblTrue);
            await ValidationForName(model);

            MannerEstimationStep31ViewModel mannerEstimationStep31ViewModel = _mannerEstimationLogic.GetMannerEstimationStep31();
            if (mannerEstimationStep31ViewModel != null)
            {
                model.IsAnyFarmExist = mannerEstimationStep31ViewModel.IsAnyFarmExist;
            }
            BindSessionIdInViewBeg(sessionId);
            BindMannerFarmNameAndIdOnNavigation(sessionId);
            model = _mannerEstimationLogic.SetMannerEstimationStep31(model);
            if (model == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in Name() action");
                return RedirectToDashboard();
            }
            if (!ModelState.IsValid)
            {
                return View(model);
            }
            model = _mannerEstimationLogic.GetMannerEstimationStep31();
            if (model == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in Name() action");
                return RedirectToDashboard();
            }
            string action = _farmNameKey;

            (bool flowControl, IActionResult? value) = RedirectForName(model, sessionId);
            if (!flowControl && value != null)
            {
                return value;
            }
            if (model.IsCopyEstimate.HasValue && model.IsCopyEstimate.Value)
            {
                MannerEstimationViewModel mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession();

                int mannerEstimationId = model.MannerEstimationId ?? Convert.ToInt32(_mannerEstimationProtector.Unprotect(model.EncryptedMannerEstimationId));
                (int newEstimationId, Error? error) = await _mannerEstimationLogic.CopyMannerEstimation(mannerEstimationId, model.Name);
                if (newEstimationId == 0 || error != null)
                {
                    TempData["CopyFromEstimates"] = Resource.MsgWeCounldNotCopyMannerEstimation;
                    return View(model);
                }

                if (newEstimationId > 0)
                {
                    RemoveMannerEstimationSessionByKey(sessionId);

                    return RedirectToAction(_mannerHubPageAction, new
                    {
                        q = mannerEstimationViewModel.EncryptedMannerFarmId,
                        r = _mannerEstimationProtector.Protect(Resource.lblTrue),
                        s = _mannerEstimationProtector.Protect(Resource.lblTrue)

                    });
                }
            }
            else
            {
                action = "CopyExistingFarmAndFieldDetails";
            }


            return RedirectToAction(action, new { sid = sessionId });
        }

        private (bool flowControl, IActionResult? value) RedirectForName(MannerEstimationStep31ViewModel model, string sessionId)
        {
            if (!string.IsNullOrWhiteSpace(model.EncryptedMannerEstimationId) && (model.IsCopyEstimate == false || model.IsCopyEstimate == null))
            {
                return (flowControl: false, value: RedirectToAction(_updateFieldOrCropDataActionName, new { sid = sessionId }));
            }
            MannerEstimationViewModel? mannerEstimation = _mannerEstimationLogic.GetMannerEstimationFromSession();
            if (mannerEstimation != null && mannerEstimation.MannerFarmId != null && string.IsNullOrWhiteSpace(mannerEstimation.EncryptedMannerEstimationId))
            {
                return (flowControl: false, value: RedirectToAction(_fieldNameKey, new { sid = sessionId }));
            }

            return (flowControl: true, value: null);
        }

        private async Task ValidationForName(MannerEstimationStep31ViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.Name))
            {
                ModelState.AddModelError("Name", Resource.MsgEnterTheName);
            }
            MannerEstimationViewModel mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession();
            if (mannerEstimationViewModel != null && !string.IsNullOrWhiteSpace(mannerEstimationViewModel.EncryptedMannerFarmId))
            {
                int mannerFarmId = Convert.ToInt32(_mannerEstimationProtector.Unprotect(mannerEstimationViewModel.EncryptedMannerFarmId));
                bool isExist = await _mannerEstimationLogic.FetchIsExistMannerEstimationsByMannerFarmIdAndName(mannerFarmId, model.Name);
                if (isExist)
                {
                    ModelState.AddModelError("Name", Resource.MsgNameAlreadyExist);
                }
            }
        }
        private Guid GetOrganisationId()
        {
            Claim? claim = HttpContext.User.FindFirst(_organisationId);
            string orgId = claim != null ? claim.Value : Guid.Empty.ToString();
            Guid.TryParse(orgId, out Guid organisationId);
            return organisationId;
        }
        private async Task<int> BuildAutumnCropNitrogenUptakeAsync(MannerEstimationStep32ViewModel model)
        {

            var payload = new
            {
                cropTypeId = model.MannerCropTypeId,
                applicationMonth = model.ApplicationDate.Value.Month
            };

            string json = JsonConvert.SerializeObject(payload);

            var (uptake, _) = await _organicManureLogic.FetchAutumnCropNitrogenUptake(json);

            return uptake.value;
        }
        private IActionResult? HandleError(Error? error, MannerEstimationStep32ViewModel model)
        {
            if (error != null && !string.IsNullOrWhiteSpace(error.Message))
            {
                ViewBag.Error = error.Message;
                return View(model);
            }

            return null;
        }

        [HttpGet("AutumnCropNitrogenUptake/{sid?}")]
        public async Task<IActionResult> AutumnCropNitrogenUptake(string? sid, string? q)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} AutumnCropNitrogenUptake() action called");
            BindSessionIdInViewBeg(sid);
            if (!string.IsNullOrWhiteSpace(q))
            {
                await BindApplicationDetailForUpdate(q);
            }
            MannerEstimationStep32ViewModel? model = await _mannerEstimationLogic.GetMannerEstimationStep32();
            if (model == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in AutumnCropNitrogenUptake() action");
                return RedirectToDashboard();
            }
            BindMannerFarmNameAndIdOnNavigation(sid);
            return View(model);

        }

        [HttpPost("AutumnCropNitrogenUptake/{sessionId?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AutumnCropNitrogenUptake([FromRoute] string? sessionId, MannerEstimationStep32ViewModel model)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} AutumnCropNitrogenUptake() post action called");
            BindMannerFarmNameAndIdOnNavigation(sessionId);
            BindSessionIdInViewBeg(sessionId);
            if (!ModelState.IsValid)
            {
                ReplaceNumericRangeError(_autumnCropNitrogenUptakeKey, _autumnCropNitrogenUptakeKey, Resource.lblAutumnCropNitrogenNUptake);
            }

            if (model.AutumnCropNitrogenUptake == null)
            {
                ModelState.AddModelError(
                    _autumnCropNitrogenUptakeKey,
                    Resource.MsgEnterAValueBeforeContinue);
            }
            else
            {
                var value = model.AutumnCropNitrogenUptake.Value;

                if (value < 0)
                {
                    ModelState.AddModelError(
                        _autumnCropNitrogenUptakeKey,
                        Resource.MsgEnterANumberWhichIsGreaterThanZero);
                }

            }
            MannerEstimationStep32ViewModel? mannerEstimationStep32ViewModel = await _mannerEstimationLogic.GetMannerEstimationStep32();
            if (mannerEstimationStep32ViewModel == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in AutumnCropNitrogenUptake() action");
                return RedirectToDashboard();
            }
            mannerEstimationStep32ViewModel.AutumnCropNitrogenUptake = model.AutumnCropNitrogenUptake;
            if (!ModelState.IsValid)
            {
                ViewBag.FieldName = mannerEstimationStep32ViewModel.FieldName;
                ViewBag.CropTypeName = mannerEstimationStep32ViewModel.CropTypeName;
                return View(_autumnCropNitrogenUptakeKey, mannerEstimationStep32ViewModel);
            }


            await _mannerEstimationLogic.SetMannerEstimationStep32(mannerEstimationStep32ViewModel);
            MannerEstimationViewModel? mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession();

            return (!string.IsNullOrWhiteSpace(mannerEstimationViewModel?.EncryptedMannerEstimationId) && string.IsNullOrWhiteSpace(mannerEstimationViewModel.EncryptedSoilOrCropTypeChangeCounter) && !mannerEstimationViewModel.IsComingForAddNewApplication && !mannerEstimationStep32ViewModel.IsManureTypeChange && !mannerEstimationStep32ViewModel.IsApplicationDateChange) ? RedirectToAction(_updateApplicationDataActionName, new { sid = sessionId }) : RedirectToAction(_conditionsAffectingNutrients, new { sid = sessionId });

        }

        [HttpGet("SoilDrainageEndDate/{sid?}")]
        public async Task<IActionResult> SoilDrainageEndDate(string? sid, string? q)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} SoilDrainageEndDate() action called");
            BindSessionIdInViewBeg(sid);
            if (!string.IsNullOrWhiteSpace(q))
            {
                await BindApplicationDetailForUpdate(q);
            }
            MannerEstimationStep32ViewModel? model = await _mannerEstimationLogic.GetMannerEstimationStep32();
            if (model == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in SoilDrainageEndDate() action");
                return RedirectToDashboard();
            }
            if (model.IsEndOfDrainageDateWarningMsgNeedToShow)
            {
                model.IsEndOfDrainageDateWarningMsgNeedToShow = false;
                await _mannerEstimationLogic.SetMannerEstimationStep32(model);
            }
            BindMannerFarmNameAndIdOnNavigation(sid);

            return View(model);
        }

        [HttpPost("SoilDrainageEndDate/{sessionId?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SoilDrainageEndDate([FromRoute] string? sessionId, MannerEstimationStep32ViewModel model)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} SoilDrainageEndDate() post action called");
            BindSessionIdInViewBeg(sessionId);
            AddErrorIfNull(model.SoilDrainageEndDate, _soilDrainageEndDateKey, Resource.MsgEnterADateBeforeContinuing);
            ValidationForDate(_soilDrainageEndDateKey);
            ValidateMinMaxSoilDrainageDate(model);
            MannerEstimationStep32ViewModel? mannerEstimationStep32ViewModel = await _mannerEstimationLogic.GetMannerEstimationStep32();
            if (mannerEstimationStep32ViewModel == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in SoilDrainageEndDate() action");
                return RedirectToDashboard();
            }
            DateTime? savedEndDate = mannerEstimationStep32ViewModel.SoilDrainageEndDate;
            mannerEstimationStep32ViewModel.SoilDrainageEndDate = model.SoilDrainageEndDate;

            if (!ModelState.IsValid)
            {
                BindMannerFarmNameAndIdOnNavigation(sessionId);
                return View(_soilDrainageEndDateKey, mannerEstimationStep32ViewModel);
            }

            DateTime? existingEndDate = await FetchSoilDrainageEndDateOfOtherApplications();
            if (existingEndDate.HasValue && existingEndDate.Value.Date != model.SoilDrainageEndDate!.Value.Date
                && !(mannerEstimationStep32ViewModel.IsEndOfDrainageDateWarningMsgNeedToShow && savedEndDate?.Date == model.SoilDrainageEndDate.Value.Date))
            {
                mannerEstimationStep32ViewModel.IsEndOfDrainageDateWarningMsgNeedToShow = true;
                await _mannerEstimationLogic.SetMannerEstimationStep32(mannerEstimationStep32ViewModel);
                BindMannerFarmNameAndIdOnNavigation(sessionId);
                return View(_soilDrainageEndDateKey, mannerEstimationStep32ViewModel);
            }
            mannerEstimationStep32ViewModel.IsEndOfDrainageDateWarningMsgNeedToShow = false;

            model = await _mannerEstimationLogic.SetMannerEstimationStep32(mannerEstimationStep32ViewModel);

            if (model.IsSoilDrainageEndDateChange)
            {
                mannerEstimationStep32ViewModel.IsTotalRainfallEnteredManual = false;
                await _mannerEstimationLogic.SetMannerEstimationStep32(mannerEstimationStep32ViewModel);
                return RedirectToAction("EffectiveRainfall", new { sid = sessionId });
            }
            MannerEstimationViewModel? mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession();
            return (!string.IsNullOrWhiteSpace(mannerEstimationViewModel?.EncryptedMannerEstimationId) && string.IsNullOrWhiteSpace(mannerEstimationViewModel.EncryptedSoilOrCropTypeChangeCounter) && !mannerEstimationViewModel.IsComingForAddNewApplication && !mannerEstimationStep32ViewModel.IsManureTypeChange && !mannerEstimationStep32ViewModel.IsApplicationDateChange) ? RedirectToAction(_updateApplicationDataActionName, new { sid = sessionId }) : RedirectToAction(_conditionsAffectingNutrients, new { sid = sessionId });
        }

        private async Task<DateTime?> FetchSoilDrainageEndDateOfOtherApplications()
        {
            MannerEstimationViewModel? mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession();
            if (mannerEstimationViewModel == null)
            {
                return null;
            }
            if (!string.IsNullOrWhiteSpace(mannerEstimationViewModel.EncryptedSoilOrCropTypeChangeCounter))
            {
                return mannerEstimationViewModel.SoilTypeOrCropTypeChangeMannerEstimationApplication?
                    .Where(x => x.ApplicationNo != mannerEstimationViewModel.SoilOrCropTypeChangeCounter && x.EndOfDrainageDate.HasValue)
                    .Select(x => x.EndOfDrainageDate!.Value.ToLocalTime())
                    .Cast<DateTime?>()
                    .FirstOrDefault();
            }
            if(!string.IsNullOrWhiteSpace(mannerEstimationViewModel.EncryptedMannerEstimationId))
            {
                int mannerEstimationId = mannerEstimationViewModel.MannerEstimationId
                ?? Convert.ToInt32(_mannerEstimationProtector.Unprotect(mannerEstimationViewModel.EncryptedMannerEstimationId));
                int currentApplicationId = mannerEstimationViewModel.IsComingForAddNewApplication ? 0 : (mannerEstimationViewModel.MannerEstimationApplicationId ?? 0);
                (List<MannerEstimationApplication> mannerApplications, _) = await _mannerEstimationLogic.FetchMannerApplicationsByMannerEstimationId(mannerEstimationId);
                return mannerApplications?
                    .Where(x => x.ID != currentApplicationId && x.EndOfDrainageDate.HasValue)
                    .Select(x => x.EndOfDrainageDate!.Value.ToLocalTime())
                    .Cast<DateTime?>()
                    .FirstOrDefault();
            }
            return null;
            
        }

        private void ValidateMinMaxSoilDrainageDate(MannerEstimationStep32ViewModel model)
        {
            if (model.SoilDrainageEndDate == null)
            {
                return;
            }

            var date = model.SoilDrainageEndDate.Value;

            if (DateTime.TryParseExact(
                    date.Date.ToString(),
                    "dd-MM-yyyy",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out _))
            {
                ModelState.AddModelError(
                    _soilDrainageEndDateKey,
                    Resource.MsgEnterValidDate);
            }

            if (!(date.Month >= (int)NMP.Commons.Enums.Month.January && date.Month <= (int)NMP.Commons.Enums.Month.April))
            {
                ModelState.AddModelError(
                    _soilDrainageEndDateKey,
                    Resource.MsgSoilDrainageEndDate1stJan30Apr);
            }
        }
        private void ValidationForDate(string key)
        {
            if (ModelState.IsValid || !ModelState.ContainsKey(key))
            {
                return;
            }

            var errors = ModelState[key]?.Errors;

            if (errors == null || errors.Count == 0)
            {
                return;
            }

            var dateError = errors[0].ErrorMessage;

            if (dateError == string.Format(Resource.MsgDateMustBeARealDate, key))
            {
                errors.Clear();
                errors.Add(Resource.MsgEnterValidDate);
                return;
            }

            var missingDateMessages = new[]
            {
        string.Format(Resource.MsgDateMustIncludeAMonth, key),
        string.Format(Resource.MsgDateMustIncludeAMonthAndYear, key),
        string.Format(Resource.MsgDateMustIncludeADayAndYear, key),
        string.Format(Resource.MsgDateMustIncludeAYear, key),
        string.Format(Resource.MsgDateMustIncludeADay, key),
        string.Format(Resource.MsgDateMustIncludeADayAndMonth, key)
    };

            if (missingDateMessages.Contains(dateError))
            {
                errors.Clear();
                errors.Add(Resource.MsgTheDateMustInclude);
            }
        }

        [HttpGet("RainfallWithinSixHour/{sid?}")]
        public async Task<IActionResult> RainfallWithinSixHour(string? sid, string? q)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} RainfallWithinSixHour() action called");
            BindSessionIdInViewBeg(sid);

            if (!string.IsNullOrWhiteSpace(q))
            {
                await BindApplicationDetailForUpdate(q);
            }
            MannerEstimationStep32ViewModel? model = await _mannerEstimationLogic.GetMannerEstimationStep32();
            if (model == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in RainfallWithinSixHour() action");
                return RedirectToDashboard();
            }
            (List<RainTypeResponse> rainType, Error error) = await _organicManureLogic.FetchRainTypeList();
            if (error != null && (!string.IsNullOrWhiteSpace(error.Message)))
            {
                ViewBag.Error = error.Message;
            }
            else
            {
                ViewBag.RainTypes = rainType;
            }

            BindMannerFarmNameAndIdOnNavigation(sid);
            return View(model);

        }

        [HttpPost("RainfallWithinSixHour/{sessionId?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RainfallWithinSixHour([FromRoute] string? sessionId, MannerEstimationStep32ViewModel model)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} RainfallWithinSixHour() post action called");
            AddErrorIfNull(model.RainfallWithinSixHoursId, "RainfallWithinSixHoursId", Resource.MsgSelectAnOptionBeforeContinuing);
            MannerEstimationStep32ViewModel? mannerEstimationStep32ViewModel = await _mannerEstimationLogic.GetMannerEstimationStep32();
            if (mannerEstimationStep32ViewModel == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in RainfallWithinSixHour() action");
                return RedirectToDashboard();
            }
            mannerEstimationStep32ViewModel.RainfallWithinSixHoursId = model.RainfallWithinSixHoursId;
            BindSessionIdInViewBeg(sessionId);
            if (!ModelState.IsValid)
            {
                BindMannerFarmNameAndIdOnNavigation(sessionId);
                return View("RainfallWithinSixHour", mannerEstimationStep32ViewModel);
            }

            await _mannerEstimationLogic.SetMannerEstimationStep32(mannerEstimationStep32ViewModel);
            MannerEstimationViewModel? mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession();
            return (!string.IsNullOrWhiteSpace(mannerEstimationViewModel?.EncryptedMannerEstimationId) && string.IsNullOrWhiteSpace(mannerEstimationViewModel.EncryptedSoilOrCropTypeChangeCounter) && !mannerEstimationViewModel.IsComingForAddNewApplication && !mannerEstimationStep32ViewModel.IsManureTypeChange && !mannerEstimationStep32ViewModel.IsApplicationDateChange) ? RedirectToAction(_updateApplicationDataActionName, new { sid = sessionId }) : RedirectToAction(_conditionsAffectingNutrients, new { sid = sessionId });
        }

        private async Task FetchDefaultTotalRainfall(MannerEstimationStep32ViewModel model)
        {
            string halfPostCode = Functions.ExtractFirstHalfPostcode(model.PostCode);

            if (model.ApplicationDate.HasValue &&
                model.SoilDrainageEndDate.HasValue)
            {
                var rainfallPostCodeApplication = new
                {
                    applicationDate = model.ApplicationDate.Value.ToString(_dateStringLiteral),
                    endOfSoilDrainageDate = model.SoilDrainageEndDate.Value.ToString(_dateStringLiteral),
                    climateDataPostcode = halfPostCode
                };

                model.TotalRainfall = await _organicManureLogic
                    .FetchRainfallByPostcodeAndDateRange(
                        JsonConvert.SerializeObject(rainfallPostCodeApplication));
            }
        }
        [HttpGet("EffectiveRainfall/{sid?}")]
        public async Task<IActionResult> EffectiveRainfall(string? sid, string? q)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog}  EffectiveRainfall() action called");
            BindSessionIdInViewBeg(sid);
            if (!string.IsNullOrWhiteSpace(q))
            {
                await BindApplicationDetailForUpdate(q);
            }
            MannerEstimationStep32ViewModel? model = await _mannerEstimationLogic.GetMannerEstimationStep32();
            if (model == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in EffectiveRainfall() action");
                return RedirectToDashboard();
            }
            if (model.IsSoilDrainageEndDateChange && model.PostCode != null && !model.IsTotalRainfallEnteredManual)
            {
                // Effective rainfall after application
                await FetchDefaultTotalRainfall(model);
                await _mannerEstimationLogic.SetMannerEstimationStep32(model);

            }
            BindMannerFarmNameAndIdOnNavigation(sid);
            return View(model);

        }


        [HttpPost("EffectiveRainfall/{sessionId?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EffectiveRainfall([FromRoute] string? sessionId, MannerEstimationStep32ViewModel model)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog}  EffectiveRainfall() post action called");
            MannerEstimationStep32ViewModel mannerEstimationStep32ViewModel = await _mannerEstimationLogic.GetMannerEstimationStep32();
            if (mannerEstimationStep32ViewModel == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in EffectiveRainfall() action");
                return RedirectToDashboard();
            }
            BindSessionIdInViewBeg(sessionId);
            BindMannerFarmNameAndIdOnNavigation(sessionId);
            if (!ModelState.IsValid)
            {
                return View("EffectiveRainfall", mannerEstimationStep32ViewModel);
            }

            await _mannerEstimationLogic.SetMannerEstimationStep32(mannerEstimationStep32ViewModel);
            MannerEstimationViewModel? mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession();
            return (!string.IsNullOrWhiteSpace(mannerEstimationViewModel?.EncryptedMannerEstimationId) && string.IsNullOrWhiteSpace(mannerEstimationViewModel.EncryptedSoilOrCropTypeChangeCounter) && !mannerEstimationViewModel.IsComingForAddNewApplication && !mannerEstimationStep32ViewModel.IsManureTypeChange && !mannerEstimationStep32ViewModel.IsApplicationDateChange) ? RedirectToAction(_updateApplicationDataActionName, new { sid = sessionId }) : RedirectToAction(_conditionsAffectingNutrients, new { sid = sessionId });
        }

        [HttpGet("EffectiveRainfallManual/{sid?}")]
        public async Task<IActionResult> EffectiveRainfallManual(string? sid)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} EffectiveRainfallManual() action called");
            MannerEstimationStep32ViewModel? model = await _mannerEstimationLogic.GetMannerEstimationStep32();
            if (model == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in EffectiveRainfallManual() action");
                return RedirectToDashboard();
            }
            BindSessionIdInViewBeg(sid);
            BindMannerFarmNameAndIdOnNavigation(sid);
            return View(model);

        }

        [HttpPost("EffectiveRainfallManual/{sessionId?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EffectiveRainfallManual([FromRoute] string? sessionId, MannerEstimationStep32ViewModel model)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} EffectiveRainfallManual() post action called");
            BindSessionIdInViewBeg(sessionId);
            BindMannerFarmNameAndIdOnNavigation(sessionId);

            AddErrorIfNull(model.TotalRainfall, _totalRainfallKey, Resource.MsgEnterRainfallAmountBeforeContinuing);
            ValidationEffectiveRainfall();
            if (model.TotalRainfall != null && (model.TotalRainfall < 0 || model.TotalRainfall > 9999))
            {
                ModelState.AddModelError(_totalRainfallKey, string.Format(Resource.MsgEnterValueInBetween, Resource.lblEffectiveRainfall, 0, 9999));

            }
            MannerEstimationStep32ViewModel? mannerEstimationStep32ViewModel = await _mannerEstimationLogic.GetMannerEstimationStep32();
            if (mannerEstimationStep32ViewModel == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in EffectiveRainfallManual() action");
                return RedirectToDashboard();
            }
            mannerEstimationStep32ViewModel.TotalRainfall = model.TotalRainfall;
            if (!ModelState.IsValid)
            {
                return View("EffectiveRainfallManual", mannerEstimationStep32ViewModel);
            }
            mannerEstimationStep32ViewModel.IsTotalRainfallEnteredManual = true;
            await _mannerEstimationLogic.SetMannerEstimationStep32(mannerEstimationStep32ViewModel);
            MannerEstimationViewModel? mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession();
            return (!string.IsNullOrWhiteSpace(mannerEstimationViewModel?.EncryptedMannerEstimationId) && string.IsNullOrWhiteSpace(mannerEstimationViewModel.EncryptedSoilOrCropTypeChangeCounter) && !mannerEstimationViewModel.IsComingForAddNewApplication && !mannerEstimationStep32ViewModel.IsManureTypeChange && !mannerEstimationStep32ViewModel.IsApplicationDateChange) ? RedirectToAction(_updateApplicationDataActionName, new { sid = sessionId }) : RedirectToAction(_conditionsAffectingNutrients, new { sid = sessionId });
        }

        private void ValidationEffectiveRainfall()
        {
            if ((!ModelState.IsValid) && ModelState.ContainsKey(_totalRainfallKey))
            {
                var RainfallError = ModelState[_totalRainfallKey]?.Errors.Count > 0 ?
                                ModelState[_totalRainfallKey]?.Errors[0].ErrorMessage.ToString() : null;

                if (RainfallError != null && RainfallError.Equals(string.Format(Resource.lblEnterNumericValue, ModelState[_totalRainfallKey].RawValue, _totalRainfallKey)))
                {
                    ModelState[_totalRainfallKey]?.Errors.Clear();
                    if (ModelState[_totalRainfallKey].RawValue.ToString().Contains("."))
                    {
                        ModelState[_totalRainfallKey]?.Errors.Add(Resource.MsgIfUserEnterDecimalValueInRainfall);
                    }
                    else
                    {
                        ModelState[_totalRainfallKey]?.Errors.Add(string.Format(Resource.MsgEnterValueInBetween, Resource.lblEffectiveRainfall, 0, 9999));
                    }
                }
            }
        }

        [HttpGet("Windspeed/{sid?}")]
        public async Task<IActionResult> Windspeed(string? sid, string? q)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} Windspeed() action called");
            BindSessionIdInViewBeg(sid);
            if (!string.IsNullOrWhiteSpace(q))
            {
                await BindApplicationDetailForUpdate(q);
            }
            MannerEstimationStep32ViewModel? model = await _mannerEstimationLogic.GetMannerEstimationStep32();
            if (model == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in Windspeed() action");
                return RedirectToDashboard();
            }
            (List<WindspeedResponse> windspeeds, Error? error) = await _organicManureLogic.FetchWindspeedList();

            if (error != null && (!string.IsNullOrWhiteSpace(error.Message)))
            {
                ViewBag.Error = error.Message;
            }
            else
            {
                ViewBag.Windspeeds = windspeeds;
            }

            BindMannerFarmNameAndIdOnNavigation(sid);
            return View(model);

        }

        [HttpPost("Windspeed/{sessionId?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Windspeed([FromRoute] string? sessionId, MannerEstimationStep32ViewModel model)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} Windspeed() post action called");
            BindSessionIdInViewBeg(sessionId);
            AddErrorIfNull(model.WindspeedId, "WindspeedID", Resource.MsgSelectAWindConditionBeforeContinuing);
            MannerEstimationStep32ViewModel? mannerEstimationStep32ViewModel = await _mannerEstimationLogic.GetMannerEstimationStep32();
            if (mannerEstimationStep32ViewModel == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in Windspeed() action");
                return RedirectToDashboard();
            }
            mannerEstimationStep32ViewModel.WindspeedId = model.WindspeedId;
            if (!ModelState.IsValid)
            {
                BindMannerFarmNameAndIdOnNavigation(sessionId);
                return await Task.FromResult(View("Windspeed", mannerEstimationStep32ViewModel));
            }


            await _mannerEstimationLogic.SetMannerEstimationStep32(mannerEstimationStep32ViewModel);
            MannerEstimationViewModel? mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession();
            return (!string.IsNullOrWhiteSpace(mannerEstimationViewModel?.EncryptedMannerEstimationId) && string.IsNullOrWhiteSpace(mannerEstimationViewModel.EncryptedSoilOrCropTypeChangeCounter) && !mannerEstimationViewModel.IsComingForAddNewApplication && !mannerEstimationStep32ViewModel.IsManureTypeChange && !mannerEstimationStep32ViewModel.IsApplicationDateChange) ? RedirectToAction(_updateApplicationDataActionName, new { sid = sessionId }) : RedirectToAction(_conditionsAffectingNutrients, new { sid = sessionId });
        }

        [HttpGet("TopsoilMoisture/{sid?}")]
        public async Task<IActionResult> TopsoilMoisture(string? sid, string? q)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} TopsoilMoisture() action called");
            BindSessionIdInViewBeg(sid);
            if (!string.IsNullOrWhiteSpace(q))
            {
                await BindApplicationDetailForUpdate(q);
            }
            MannerEstimationStep32ViewModel? model = await _mannerEstimationLogic.GetMannerEstimationStep32();
            if (model == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in TopsoilMoisture() action");
                return RedirectToDashboard();
            }
            (List<MoistureTypeResponse> moisterTypes, Error error) = await _organicManureLogic.FetchMoisterTypeList();
            if (error != null && (!string.IsNullOrWhiteSpace(error.Message)))
            {
                ViewBag.Error = error.Message;
            }
            else
            {
                ViewBag.moisterTypes = moisterTypes;
            }
            BindMannerFarmNameAndIdOnNavigation(sid);

            return View(model);

        }

        [HttpPost("TopsoilMoisture/{sessionId?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TopsoilMoisture([FromRoute] string? sessionId, MannerEstimationStep32ViewModel model)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog}  TopsoilMoisture() post action called");
            BindSessionIdInViewBeg(sessionId);
            AddErrorIfNull(model.MoistureTypeId, "MoistureTypeId", Resource.MsgSelectATopsoilWetnessConditionBeforeContinuing);
            MannerEstimationStep32ViewModel? mannerEstimationStep32ViewModel = await _mannerEstimationLogic.GetMannerEstimationStep32();
            if (mannerEstimationStep32ViewModel == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in TopsoilMoisture() action");
                return RedirectToDashboard();
            }
            mannerEstimationStep32ViewModel.MoistureTypeId = model.MoistureTypeId;
            BindMannerFarmNameAndIdOnNavigation(sessionId);
            if (!ModelState.IsValid)
            {
                return View("TopsoilMoisture", mannerEstimationStep32ViewModel);
            }

            await _mannerEstimationLogic.SetMannerEstimationStep32(mannerEstimationStep32ViewModel);
            MannerEstimationViewModel? mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession();
            return (!string.IsNullOrWhiteSpace(mannerEstimationViewModel?.EncryptedMannerEstimationId) && string.IsNullOrWhiteSpace(mannerEstimationViewModel.EncryptedSoilOrCropTypeChangeCounter) && !mannerEstimationViewModel.IsComingForAddNewApplication && !mannerEstimationStep32ViewModel.IsManureTypeChange && !mannerEstimationStep32ViewModel.IsApplicationDateChange) ? RedirectToAction(_updateApplicationDataActionName, new { sid = sessionId }) : RedirectToAction(_conditionsAffectingNutrients, new { sid = sessionId });
        }


        private async Task BindPostCodeAndCropTypeDataForAddNewApplication(MannerEstimationStep32ViewModel model, string sid)
        {
            MannerEstimationViewModel? mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession(sid);

            if (mannerEstimationViewModel?.IsComingForAddNewApplication == true || (!string.IsNullOrWhiteSpace(mannerEstimationViewModel?.EncryptedMannerFarmId)))
            {
                if (!string.IsNullOrWhiteSpace(mannerEstimationViewModel.EncryptedMannerEstimationId))
                {
                    int mannerEstimateId = Convert.ToInt32(_mannerEstimationProtector.Unprotect(mannerEstimationViewModel.EncryptedMannerEstimationId));
                    (MannerEstimation? mannerEstimate, _) = await _mannerEstimationLogic.FetchMannerEstimateById(mannerEstimateId);
                    if (mannerEstimate != null)
                    {
                        (MannerFarm? mannerFarm, _) = await _mannerEstimationLogic.FetchMannerFarmById(mannerEstimate.MannerFarmID.Value);
                        if (mannerFarm != null)
                        {
                            model.PostCode = mannerFarm.Postcode;
                            model.CropTypeId = mannerEstimate.CropTypeID;
                            model.MannerCropTypeId = mannerEstimate.MannerCropTypeID;
                        }
                    }
                }
                else
                {
                    int mannerFarmId = Convert.ToInt32(_mannerEstimationProtector.Unprotect(mannerEstimationViewModel.EncryptedMannerFarmId));
                    (MannerFarm? mannerFarm, _) = await _mannerEstimationLogic.FetchMannerFarmById(mannerFarmId);
                    if (mannerFarm != null)
                    {
                        model.PostCode = mannerFarm.Postcode;
                        model.CropTypeId = mannerEstimationViewModel.MannerEstimationStep9.CropTypeId;
                        model.MannerCropTypeId = mannerEstimationViewModel.MannerEstimationStep9.MannerCropTypeId;
                    }
                }

                _mannerEstimationLogic.SetMannerEstimationStep32(model);
            }
        }

        [HttpGet("ConditionsAffectingNutrients/{sid?}")]
        public async Task<IActionResult> ConditionsAffectingNutrients(string? sid)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} ConditionsAffectingNutrients() action called");
            MannerEstimationStep32ViewModel? model = await _mannerEstimationLogic.GetMannerEstimationStep32();
            Error error = new Error();
            try
            {
                if (model == null)
                {
                    _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in ConditionsAffectingNutrients() action");
                    return RedirectToDashboard();
                }
                model.IsSoilDrainageEndDateChange = false;
                BindSessionIdInViewBeg(sid);
                BindMannerFarmNameAndIdOnNavigation(sid);
                if (string.IsNullOrWhiteSpace(model.EncryptedSoilOrCropTypeChangeCounter))
                {
                    await BindPostCodeAndCropTypeDataForAddNewApplication(model, sid);
                }
                //Autumn crop Nitrogen uptake
                if (model.AutumnCropNitrogenUptake == null)
                {
                    model.AutumnCropNitrogenUptake = await BuildAutumnCropNitrogenUptakeAsync(model);
                }
                //Soil drainage end date
                await SoilDrainageEndDateBinding(model);

                // Rainfall within 6 hours
                RainTypeResponse rainType;

                if (model.RainfallWithinSixHoursId.HasValue)
                {
                    (rainType, error) = await _organicManureLogic
                        .FetchRainTypeById(model.RainfallWithinSixHoursId.Value);
                }
                else
                {
                    (rainType, error) = await _organicManureLogic
                        .FetchRainTypeDefault();
                }

                var result = HandleError(error, model);
                if (result != null)
                {
                    return result;
                }
                model.RainfallWithinSixHoursId ??= rainType.ID;
                model.RainfallWithinSixHours = rainType.Name;


                if (model.PostCode != null && !model.IsTotalRainfallEnteredManual)
                {
                    await FetchDefaultTotalRainfall(model);
                }


                // Windspeed during application
                WindspeedResponse? windspeed;

                (windspeed, Error? errorForWindSpeed) = model.WindspeedId.HasValue
                    ? await _organicManureLogic.FetchWindspeedById(model.WindspeedId.Value)
                    : await _organicManureLogic.FetchWindspeedDataDefault();

                result = HandleError(errorForWindSpeed, model);
                if (result != null)
                {
                    return result;
                }
                model.WindspeedId = windspeed?.ID;
                model.Windspeed = windspeed?.Name;


                // Topsoil moisture
                MoistureTypeResponse moistureType;

                if (model.MoistureTypeId.HasValue)
                {
                    (moistureType, error) = await _organicManureLogic
                        .FetchMoisterTypeById(model.MoistureTypeId.Value);
                }
                else
                {
                    (moistureType, error) = await _organicManureLogic
                        .FetchMoisterTypeDefaultByApplicationDate(
                            model.ApplicationDate.Value.Date.ToString("yyyy-MM-dd"));
                }

                result = HandleError(error, model);
                if (result != null)
                {
                    return result;
                }
                model.MoistureTypeId ??= moistureType.ID;
                model.MoistureType = moistureType.Name;
                _mannerEstimationLogic.SetMannerEstimationStep32(model);

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Manner Estimation Controller : Exception in ConditionsAffectingNutrients() action : {Message}, {StackTrace}", ex.Message, ex.StackTrace);
                ViewBag.Error = ex.Message;
                return View(model);
            }


            return View(model);
        }


        [HttpPost("ConditionsAffectingNutrients/{sessionId?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConditionsAffectingNutrients([FromRoute] string? sessionId, MannerEstimationStep32ViewModel model)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} ConditionsAffectingNutrients() post action called");
            BindSessionIdInViewBeg(sessionId);
            BindMannerFarmNameAndIdOnNavigation(sessionId);
            if (!ModelState.IsValid)
            {
                return View(_conditionsAffectingNutrients, model);
            }
            try
            {
                MannerEstimationViewModel? mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession();
                if (mannerEstimationViewModel == null)
                {
                    _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in ConditionsAffectingNutrients() action");
                    return RedirectToDashboard();
                }
                if (!string.IsNullOrWhiteSpace(mannerEstimationViewModel.EncryptedSoilOrCropTypeChangeCounter) && mannerEstimationViewModel.SoilTypeOrCropTypeChangeMannerEstimationApplication?.Count > 0)
                {
                    mannerEstimationViewModel.MannerEstimationStep32.AutumnCropNitrogenUptake = model.AutumnCropNitrogenUptake;
                    mannerEstimationViewModel.MannerEstimationStep32.TotalRainfall = model.TotalRainfall;
                    mannerEstimationViewModel.MannerEstimationStep32.SoilDrainageEndDate = model.SoilDrainageEndDate;
                    mannerEstimationViewModel.MannerEstimationStep32.WindspeedId = model.WindspeedId;
                    mannerEstimationViewModel.MannerEstimationStep32.MoistureTypeId = model.MoistureTypeId;
                    mannerEstimationViewModel.MannerEstimationStep32.RainfallWithinSixHoursId = model.RainfallWithinSixHoursId;
                    return await RedirectForConditionPageIfSoilTypeChange(mannerEstimationViewModel.MannerEstimationStep32.EncryptedSoilOrCropTypeChangeCounter, sessionId);
                }
                (bool isSuccess, IActionResult? action) = await RedirectForConditionPage(sessionId, mannerEstimationViewModel);
                if (!isSuccess && action != null)
                {
                    return action;
                }

                Guid organisationId = GetOrganisationId();
                (bool flowControl, IActionResult? value) = await CheckIsSameFarmNameInSameOrg(mannerEstimationViewModel);
                if (!flowControl && value != null)
                {
                    return value;
                }

                (MannerFarmEstimationApplicationResponse? mannerFarmEstimationApplicationResult, Error? error)
                   = await _mannerEstimationLogic.AddMannerFarmEstimation(organisationId);

                if (!string.IsNullOrWhiteSpace(error?.Message))
                {
                    TempData[_conditionsAffectingNutrientsErrorKey] = error.Message;
                    return View(model);
                }

                if (mannerFarmEstimationApplicationResult != null && mannerFarmEstimationApplicationResult.MannerEstimation.ID != null)
                {
                    RemoveMannerEstimationSessionByKey(sessionId);
                    (string sId, _) = await BindDataWithNewSessionId(mannerFarmEstimationApplicationResult.MannerEstimation.ID.Value);
                    return RedirectToAction(_mannerEstimationResultKey, new
                    {
                        q = _mannerEstimationProtector.Protect(
                          mannerFarmEstimationApplicationResult.MannerEstimation.ID.ToString()),
                        r = _mannerEstimationProtector.Protect(Resource.lblTrue),
                        sid = sId
                    });
                }
                return View(model);


            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{_mannerEstimationControllerForLog}  Exception in ConditionsAffectingNutrients() post action");
                TempData[_conditionsAffectingNutrientsErrorKey] = ex.Message;
                return View(model);
            }

        }

        private async Task SoilDrainageEndDateBinding(MannerEstimationStep32ViewModel? model)
        {
            if (model.SoilDrainageEndDate == null)
            {
                model.SoilDrainageEndDate = await FetchSoilDrainageEndDateOfOtherApplications();
            }
            if (model.SoilDrainageEndDate == null)
            {
                BindSoilDraingeDate(model);
            }
        }
        private async Task<(string sessionId, MannerEstimationViewModel? mannerEstimationViewModel)> BindDataWithNewSessionId(int mannerEstimateId)
        {
            string sessionId = _mannerEstimationLogic.SetMannerEstimationToSession(new MannerEstimationViewModel());
            MannerEstimationViewModel? mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession(sessionId);
            mannerEstimationViewModel = mannerEstimationViewModel ?? new MannerEstimationViewModel();
            (MannerEstimation? mannerEst, _) = await _mannerEstimationLogic.FetchMannerEstimateById(mannerEstimateId);
            if (mannerEst != null)
            {
                mannerEstimationViewModel.MannerFarmId = mannerEst.MannerFarmID;
                mannerEstimationViewModel.EncryptedMannerFarmId = _mannerEstimationProtector.Protect(mannerEst.MannerFarmID.ToString());
                _mannerEstimationLogic.SetMannerEstimationToSession(mannerEstimationViewModel);
                await _mannerEstimationLogic.BindFarmDataForMannerEstimateUpdateOrCreate(mannerEstimationViewModel.MannerFarmId.Value, sessionId);
                mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession(sessionId);
            }

            return (sessionId, mannerEstimationViewModel);
        }


        private async Task<(bool flowControl, IActionResult? value)> RedirectForConditionPage(string? sessionId, MannerEstimationViewModel? mannerEstimationViewModel)
        {
            if (mannerEstimationViewModel != null && (mannerEstimationViewModel.IsNewEstimate && mannerEstimationViewModel.MannerFarmId != null))
            {
                (bool isSccuess, IActionResult? action) = await CheckIsSameNameInSameFarm(mannerEstimationViewModel, mannerEstimationViewModel.MannerFarmId ?? 0);
                if (!isSccuess && action != null)
                {
                    return (flowControl: false, value: action);
                }
                return (flowControl: false, value: RedirectToAction("AddNewMannerEstimate", new { sid = sessionId }));
            }
            if (mannerEstimationViewModel != null && (!mannerEstimationViewModel.IsComingForAddNewApplication && !string.IsNullOrWhiteSpace(mannerEstimationViewModel.EncryptedMannerEstimationId)))
            {
                return (flowControl: false, value: RedirectToAction(_updateApplicationDataActionName, new { sid = sessionId }));
            }
            if (mannerEstimationViewModel?.IsComingForAddNewApplication == true)
            {
                mannerEstimationViewModel.MannerEstimationId = Convert.ToInt32(_mannerEstimationProtector.Unprotect(mannerEstimationViewModel.EncryptedMannerEstimationId));
                (List<MannerEstimationApplication> mannerEstimationApplication, _) = await _mannerEstimationLogic.FetchMannerApplicationsByMannerEstimationId(mannerEstimationViewModel.MannerEstimationId ?? 0);
                if (mannerEstimationApplication.Count == 3)
                {
                    TempData[_conditionsAffectingNutrientsErrorKey] = Resource.lblMaximumNoOfApplicationIsReached;
                    return (flowControl: false, value: View(_conditionsAffectingNutrients, mannerEstimationViewModel.MannerEstimationStep32));

                }
                return (flowControl: false, value: RedirectToAction("AddApplicationData", new { sid = sessionId }));
            }

            return (flowControl: true, value: null);
        }
        [HttpGet("RedirectForConditionPageIfSoilTypeChange/{sid?}")]
        public async Task<IActionResult> RedirectForConditionPageIfSoilTypeChange(string encryptedSoilOrCropTypeChangeCounter, string sid)
        {
            if (!string.IsNullOrWhiteSpace(encryptedSoilOrCropTypeChangeCounter))
            {
                MannerEstimationViewModel? mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession();
                if (mannerEstimationViewModel != null)
                {
                    if (mannerEstimationViewModel.SoilTypeOrCropTypeChangeMannerEstimationApplication?.Count == mannerEstimationViewModel.SoilOrCropTypeChangeCounter)
                    {
                        return RedirectToAction("UpdateOnSoilTypeChange", new { sid = sid });
                    }
                    mannerEstimationViewModel.SoilOrCropTypeChangeCounter++;
                    mannerEstimationViewModel.EncryptedSoilOrCropTypeChangeCounter = _mannerEstimationProtector.Protect(mannerEstimationViewModel.SoilOrCropTypeChangeCounter.ToString());
                    await BindDataInModelIfSoilOrCropTypeChange(mannerEstimationViewModel);
                    _mannerEstimationLogic.SetMannerEstimationToSession(mannerEstimationViewModel);
                    if (mannerEstimationViewModel.IsSowingDateChange && mannerEstimationViewModel.IsComingForSowingDateChange)
                    {
                        return RedirectToAction(_conditionsAffectingNutrients, new { sid = sid });
                    }
                }

            }

            return RedirectToAction(_applicationDateKey, new { sid = sid });
        }
        [HttpGet("UpdateOnSoilTypeChange/{sid?}")]
        public async Task<IActionResult> UpdateOnSoilTypeChange(string sid)
        {
            MannerEstimationViewModel? mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession(sid);
            (MannerEstimation? mannerEstimation, Error? error) = await _mannerEstimationLogic.UpdateMannerEstimationByIdWithApplication(sid);
            if (!string.IsNullOrWhiteSpace(error?.Message))
            {
                TempData[_mannerEstimationResultErrorKey] = error.Message;
                return RedirectToAction("RedirectFromMannerHubPage", new
                {
                    q = mannerEstimationViewModel?.EncryptedMannerEstimationId,
                    r = _mannerEstimationProtector.Protect(_mannerEstimationResultKey)
                });
            }
            return await RedirectForFieldDataUpdate(sid, mannerEstimation);
        }

        private async Task<IActionResult> RedirectForFieldDataUpdate(string sid, MannerEstimation? mannerEstimation)
        {
            RemoveMannerEstimationSessionByKey(sid);
            string succesMsg = Resource.lblFarmFieldCropDataUpdated;
            return await RedirectToResultWithSuccessValues(mannerEstimation.ID.Value, succesMsg, "FarmFieldAndCrop");
        }

        [HttpGet("BackRedirectForConditionPage/{sid?}")]
        public async Task<IActionResult> BackRedirectForConditionPage(string sid)
        {
            MannerEstimationViewModel? estimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession(sid);
            if (estimationViewModel == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in BackRedirectForConditionPage() action");
                return RedirectToDashboard();
            }
            MannerEstimationStep26ViewModel? mannerEstimationStep26ViewModel = estimationViewModel.MannerEstimationStep26;
            if (estimationViewModel.IsSowingDateChange && estimationViewModel.IsComingForSowingDateChange)
            {
                if (estimationViewModel.SoilOrCropTypeChangeCounter != 1)
                {
                    estimationViewModel.SoilOrCropTypeChangeCounter--;
                    await BindDataInModelIfSoilOrCropTypeChange(estimationViewModel, false);
                    _mannerEstimationLogic.SetMannerEstimationToSession(estimationViewModel);
                }
                estimationViewModel.EncryptedSoilOrCropTypeChangeCounter = _mannerEstimationProtector.Protect(estimationViewModel.SoilOrCropTypeChangeCounter.ToString());
                _mannerEstimationLogic.SetMannerEstimationToSession(estimationViewModel);
                return RedirectToAction(_conditionsAffectingNutrients, new { sid = sid });
            }
            if (mannerEstimationStep26ViewModel.ApplicationRateMethod.HasValue && (mannerEstimationStep26ViewModel.ApplicationRateMethod.Value == (int)NMP.Commons.Enums.ApplicationRate.EnterAnApplicationRate))
            {
                return RedirectToAction("ManualApplicationRate", new { sid = sid });
            }
            else if (mannerEstimationStep26ViewModel.ApplicationRateMethod.HasValue && (mannerEstimationStep26ViewModel.ApplicationRateMethod.Value == (int)NMP.Commons.Enums.ApplicationRate.CalculateBasedOnAreaAndQuantity))
            {
                return RedirectToAction("AreaQuantity", new { sid = sid });
            }
            else
            {
                return RedirectToAction(_applicationRateMethodAction, new { sid = sid });
            }
        }
        private async Task<(bool flowControl, IActionResult? value)> CheckIsSameFarmNameInSameOrg(MannerEstimationViewModel? mannerEstimationViewModel)
        {
            Guid organisationId = GetOrganisationId();
            bool isExist = await _mannerEstimationLogic.FetchIsExistMannerFarmByOrgIdAndName(organisationId, mannerEstimationViewModel.MannerEstimationStep1.FarmName);
            if (isExist)
            {
                ModelState.AddModelError(_farmNameKey, Resource.MsgFarmNameAlreadyExist);
                TempData[_conditionsAffectingNutrientsErrorKey] = Resource.MsgFarmNameAlreadyExist;
            }
            if (!ModelState.IsValid)
            {
                return (flowControl: false, value: View(_conditionsAffectingNutrients, mannerEstimationViewModel.MannerEstimationStep32));
            }

            return (flowControl: true, value: null);
        }
        private async Task<(bool flowControl, IActionResult? value)> CheckIsSameNameInSameFarm(MannerEstimationViewModel? mannerEstimationViewModel, int manerFarmId)
        {
            bool isExist = await _mannerEstimationLogic.FetchIsExistMannerEstimationsByMannerFarmIdAndName(manerFarmId, mannerEstimationViewModel.MannerEstimationStep31.Name);
            if (isExist)
            {
                ModelState.AddModelError(_farmNameKey, Resource.MsgNameAlreadyExist);
                TempData[_conditionsAffectingNutrientsErrorKey] = Resource.MsgNameAlreadyExist;
            }
            if (!ModelState.IsValid)
            {
                return (flowControl: false, value: View(_conditionsAffectingNutrients, mannerEstimationViewModel.MannerEstimationStep32));
            }

            return (flowControl: true, value: null);
        }

        private static void BindSoilDraingeDate(MannerEstimationStep32ViewModel model)
        {

            var applicationDate = model.ApplicationDate.Value;

            var targetYear = applicationDate.Month >= 8
                ? applicationDate.AddYears(1).Year
                : applicationDate.Year;

            model.SoilDrainageEndDate = new DateTime(
                targetYear,
                (int)NMP.Commons.Enums.Month.March,
                31,
                0,
                0,
                0,
                DateTimeKind.Utc
            );

        }
        [HttpGet("UpdateNitrogenPriceQuestion/{sid?}")]
        public async Task<IActionResult> UpdateNitrogenPriceQuestion(string? sid)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} UpdateNitrogenPriceQuestion() action called");
            MannerEstimationStep33ViewModel? model = _mannerEstimationLogic.GetMannerEstimationStep33();
            if (model == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in UpdateNitrogenPriceQuestion() action");
                return RedirectToDashboard();
            }

            BindMannerFarmNameAndIdOnNavigation(sid);
            int mannerEstimationId = Convert.ToInt32(_mannerEstimationProtector.Unprotect(model.EncryptedMannerEstimateId));
            (MannerEstimation? mannerEstimation, Error? error) = await _mannerEstimationLogic.FetchMannerEstimateById(mannerEstimationId);
            BindSessionIdInViewBeg(sid);
            if (!string.IsNullOrWhiteSpace(error?.Message) && mannerEstimation == null)
            {
                TempData[_nutrientProductErrorKey] = error.Message;
                return RedirectToAction("NutrientProduct", new { sid = sid, q = model.EncryptedMannerEstimateId });
            }
            if (!model.UpdateNitrogenPriceQuestion.HasValue)
            {
                model.UpdateNitrogenPriceQuestion = mannerEstimation.IsNitrogenPriceBasedOnNutrientPrice ? (int)NMP.Commons.Enums.UpdateNutrientPriceQuestion.UpdateByNutrientPrice : (int)NMP.Commons.Enums.UpdateNutrientPriceQuestion.UpdateByProductPrice;
                _mannerEstimationLogic.SetMannerEstimationStep33(model);
            }
            return View(model);

        }

        [HttpPost("UpdateNitrogenPriceQuestion/{sessionId?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateNitrogenPriceQuestion([FromRoute] string? sessionId, MannerEstimationStep33ViewModel model)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog}  UpdateNitrogenPriceQuestion() post action called");
            AddErrorIfNull(model.UpdateNitrogenPriceQuestion, "UpdateNitrogenPriceQuestion", Resource.MsgSelectAnOptionBeforeContinuing);

            BindMannerFarmNameAndIdOnNavigation(sessionId);
            BindSessionIdInViewBeg(sessionId);
            MannerEstimationStep33ViewModel? mannerEstimationStep33ViewModelmodel = _mannerEstimationLogic.GetMannerEstimationStep33();
            if (mannerEstimationStep33ViewModelmodel == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in UpdateNitrogenPriceQuestion() action");
                return RedirectToDashboard();
            }
            if (!ModelState.IsValid)
            {
                return View(model);
            }
            model.MannerEstimateId = Convert.ToInt32(_mannerEstimationProtector.Unprotect(mannerEstimationStep33ViewModelmodel.EncryptedMannerEstimateId));
            _mannerEstimationLogic.SetMannerEstimationStep33(model);
            return RedirectToAction("UpdateNitrogenPrice", new { sid = sessionId });
        }

        [HttpGet("NutrientProduct/{sid?}")]
        public async Task<IActionResult> NutrientProduct(string? sid, string q, string r)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} NutrientProduct() action called");
            MannerEstimationStep35ViewModel? model = _mannerEstimationLogic.GetMannerEstimationStep35();
            if (model == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in NutrientProduct() action");
                return RedirectToDashboard();
            }
            int nutrientId = 1;
            BindMannerFarmNameAndIdOnNavigation(sid);
            if (!string.IsNullOrWhiteSpace(r))
            {
                nutrientId = Convert.ToInt32(_mannerEstimationProtector.Unprotect(r));
            }
            BindSessionIdInViewBeg(sid);
            (List<NutrientProductResponse> nutrientProducts, Error? error) = await _mannerEstimationLogic.FetchNutrientProductByNutrientId(nutrientId);
            if (!string.IsNullOrWhiteSpace(error?.Message))
            {
                TempData[_mannerEstimationResultErrorKey] = error.Message;
                return RedirectToAction(_mannerEstimationResultKey, new { q = q, sid = sid });
            }

            var productList = nutrientProducts.Select(x => new
            {
                Value = x.id.ToString(),
                Text = x.name,
                Hint = string.Format("{0:0.##} {1} {2}", x.nutrientPercentage, Resource.lblPercent, Resource.lblNitrogenLowercase)
            }).ToList();

            model.EncryptedMannerEstimateId = q;
            model.MannerEstimateId = Convert.ToInt32(_mannerEstimationProtector.Unprotect(q));
            (MannerEstimation? mannerEstimation, error) = await _mannerEstimationLogic.FetchMannerEstimateById(model.MannerEstimateId ?? 0);
            if (!string.IsNullOrWhiteSpace(error?.Message) && mannerEstimation == null)
            {
                TempData[_mannerEstimationResultErrorKey] = error.Message;
                return RedirectToAction(_mannerEstimationResultKey, new { q = q, sid = sid });
            }

            int defaultNitrogenProductId = BindDefaultNutrientProductId(nutrientId, mannerEstimation);

            if (!model.NutrientProductId.HasValue)
            {
                model.NutrientProductId = nutrientProducts
                    .Where(x => x.id == defaultNitrogenProductId)
                    .Select(x => (int?)x.id)
                    .FirstOrDefault();
            }

            ViewBag.NutrientProductList = productList;


            model.NutrientId = nutrientId;

            _mannerEstimationLogic.SetMannerEstimationStep35(model);

            if (productList.Count == 1)
            {
                if (model.NutrientId == (int)NMP.Commons.Enums.MannerNutrients.Phosphorus)
                {
                    return RedirectToAction("UpdatePhosphorusPriceQuestion", new { sid = sid });
                }
                else
                {
                    return RedirectToAction("UpdatePotashPriceQuestion", new { sid = sid });
                }
            }


            BindMannerFarmNameAndIdOnNavigation(sid);

            return View(model);

        }
        [HttpPost("NutrientProduct/{sessionId?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> NutrientProduct([FromRoute] string? sessionId, MannerEstimationStep35ViewModel model)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog}  NutrientProduct() post action called");
            AddErrorIfNull(model.NutrientProductId, "NutrientProductId", Resource.MsgSelectAnOptionBeforeContinuing);
            BindMannerFarmNameAndIdOnNavigation(sessionId);
            MannerEstimationStep35ViewModel? mannerEstimationStep35ViewModel = _mannerEstimationLogic.GetMannerEstimationStep35();
            if (mannerEstimationStep35ViewModel == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in NutrientProduct() action");
                return RedirectToDashboard();
            }
            BindSessionIdInViewBeg(sessionId);
            if (!ModelState.IsValid)
            {
                (List<NutrientProductResponse> nutrientProducts, Error? error) = await _mannerEstimationLogic.FetchNutrientProductByNutrientId((int)NMP.Commons.Enums.MannerNutrients.Nitrogen);
                if (!string.IsNullOrWhiteSpace(error?.Message))
                {
                    TempData[_nutrientProductErrorKey] = error.Message;
                    return View(model);
                }

                var productList = nutrientProducts.Select(x => new
                {
                    Value = x.id.ToString(),
                    Text = x.name,
                    Hint = string.Format("{0:0.##} {1}", x.nutrientPercentage, Resource.lblNitrogenLowercase)
                }).ToList();

                (MannerEstimation? mannerEstimation, error) = await _mannerEstimationLogic.FetchMannerEstimateById(mannerEstimationStep35ViewModel.MannerEstimateId ?? 0);
                if (!string.IsNullOrWhiteSpace(error?.Message) && mannerEstimation == null)
                {
                    TempData[_nutrientProductErrorKey] = error.Message;
                    return View(model);
                }
                if (!model.NutrientProductId.HasValue)
                {
                    model.NutrientProductId = nutrientProducts
                        .Where(x => x.id == mannerEstimation.NitrogenProductId)
                        .Select(x => (int?)x.id)
                        .FirstOrDefault();
                }
                if (!model.NutrientProductId.HasValue)
                {
                    model.NutrientProductId = nutrientProducts
                        .Where(x => x.isNutrientDefaultProduct)
                        .Select(x => (int?)x.id)
                        .FirstOrDefault();
                }
                ViewBag.NutrientProductList = productList;

                model = _mannerEstimationLogic.GetMannerEstimationStep35();
                return View(model);
            }
            model.MannerEstimateId = Convert.ToInt32(_mannerEstimationProtector.Unprotect(mannerEstimationStep35ViewModel.EncryptedMannerEstimateId));

            _mannerEstimationLogic.SetMannerEstimationStep35(model);
            MannerEstimationViewModel? mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession();

            if (mannerEstimationViewModel != null)
            {
                await RecalculateNutrientPrices(mannerEstimationStep35ViewModel, mannerEstimationViewModel);
            }
            return RedirectToAction("UpdateNitrogenPriceQuestion", new { sid = sessionId });
        }

        private static int BindDefaultNutrientProductId(int nutrientId, MannerEstimation? mannerEstimation)
        {
            int defaultNitrogenProductId = 0;
            if (nutrientId == (int)NMP.Commons.Enums.MannerNutrients.Nitrogen)
            {
                defaultNitrogenProductId = mannerEstimation.NitrogenProductId;
            }
            else if (nutrientId == (int)NMP.Commons.Enums.MannerNutrients.Phosphorus)
            {
                defaultNitrogenProductId = mannerEstimation.PhosphateProductId;
            }
            else if (nutrientId == (int)NMP.Commons.Enums.MannerNutrients.Potassium)
            {
                defaultNitrogenProductId = mannerEstimation.PotashProductId;
            }

            return defaultNitrogenProductId;
        }


        private async Task RecalculateNutrientPrices(MannerEstimationStep35ViewModel mannerEstimationStep35ViewModel, MannerEstimationViewModel mannerEstimationViewModel)
        {
            if (mannerEstimationStep35ViewModel.NutrientId == (int)NMP.Commons.Enums.MannerNutrients.Nitrogen && mannerEstimationViewModel.MannerEstimationStep34 != null && mannerEstimationViewModel.MannerEstimationStep34.NitrogenProductPrice != null)
            {
                mannerEstimationViewModel.MannerEstimationStep34.UpdateNitrogenPriceQuestion = (int)NMP.Commons.Enums.UpdateNutrientPriceQuestion.UpdateByNutrientPrice;
                await _mannerEstimationLogic.SetMannerEstimationStep34(mannerEstimationViewModel.MannerEstimationStep34);
            }
            else if (mannerEstimationStep35ViewModel.NutrientId == (int)NMP.Commons.Enums.MannerNutrients.Phosphorus && mannerEstimationViewModel.MannerEstimationStep37 != null && mannerEstimationViewModel.MannerEstimationStep37.PhosphorusProductPrice != null)
            {
                mannerEstimationViewModel.MannerEstimationStep37.UpdatePhosphorusPriceQuestion = (int)NMP.Commons.Enums.UpdateNutrientPriceQuestion.UpdateByNutrientPrice;
                await _mannerEstimationLogic.SetMannerEstimationStep37(mannerEstimationViewModel.MannerEstimationStep37);
            }
            else if (mannerEstimationStep35ViewModel.NutrientId == (int)NMP.Commons.Enums.MannerNutrients.Potassium && mannerEstimationViewModel.MannerEstimationStep39 != null && mannerEstimationViewModel.MannerEstimationStep39.PotashProductPrice != null)
            {
                mannerEstimationViewModel.MannerEstimationStep39.UpdatePotashPriceQuestion = (int)NMP.Commons.Enums.UpdateNutrientPriceQuestion.UpdateByNutrientPrice;
                await _mannerEstimationLogic.SetMannerEstimationStep39(mannerEstimationViewModel.MannerEstimationStep39);
            }
        }

        [HttpGet("UpdateNitrogenPrice/{sid?}")]
        public async Task<IActionResult> UpdateNitrogenPrice(string? sid)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} UpdateNitrogenPrice() action called");
            MannerEstimationStep34ViewModel? model = await _mannerEstimationLogic.GetMannerEstimationStep34();
            if (model == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in UpdateNitrogenPrice() action");
                return RedirectToDashboard();
            }
            BindMannerFarmNameAndIdOnNavigation(sid);
            BindSessionIdInViewBeg(sid);
            return View(model);

        }

        [HttpPost("UpdateNitrogenPrice/{sessionId?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateNitrogenPrice([FromRoute] string? sessionId, MannerEstimationStep34ViewModel model)
        {
            string nitrogenProductPriceKey = "NitrogenProductPrice";
            _logger.LogTrace($"{_mannerEstimationControllerForLog}  UpdateNutrientPrice() post action called");

            MannerEstimationStep34ViewModel? mannerEstimationStep34ViewModel = await _mannerEstimationLogic.GetMannerEstimationStep34();
            if (mannerEstimationStep34ViewModel == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in UpdateNitrogenPrice() action");
                return RedirectToDashboard();
            }
            BindMannerFarmNameAndIdOnNavigation(sessionId);
            ValidateNitrogenPrice(model, nitrogenProductPriceKey, mannerEstimationStep34ViewModel);
            BindSessionIdInViewBeg(sessionId);
            if (!ModelState.IsValid)
            {
                if (mannerEstimationStep34ViewModel.UpdateNitrogenPriceQuestion == (int)NMP.Commons.Enums.UpdateNutrientPriceQuestion.UpdateByProductPrice)
                {
                    mannerEstimationStep34ViewModel.NitrogenProductPrice = model.NitrogenProductPrice;
                }
                else
                {
                    mannerEstimationStep34ViewModel.NitrogenPrice = model.NitrogenPrice;
                }
                return View(mannerEstimationStep34ViewModel);
            }

            model.MannerEstimateId = Convert.ToInt32(_mannerEstimationProtector.Unprotect(mannerEstimationStep34ViewModel.EncryptedMannerEstimateId));
            await _mannerEstimationLogic.SetMannerEstimationStep34(model);
            (MannerEstimation? mannerEstimation, Error? error) = await _mannerEstimationLogic.UpdateMannerEstimation(model.MannerEstimateId);
            if (!string.IsNullOrWhiteSpace(error?.Message))
            {
                TempData["NitrogenPriceError"] = error.Message;
                return View(model);
            }

            string successMsg = Resource.lblNutrientPricesAndFinancialValueUpdated;

            return await RedirectToResultWithSuccessValues(mannerEstimation.ID.Value, successMsg, "FinancialValue");
        }

        private void ValidateNitrogenPrice(MannerEstimationStep34ViewModel model, string nitrogenProductPriceKey, MannerEstimationStep34ViewModel mannerEstimationStep34ViewModel)
        {
            if (mannerEstimationStep34ViewModel.UpdateNitrogenPriceQuestion == (int)NMP.Commons.Enums.UpdateNutrientPriceQuestion.UpdateByProductPrice)
            {
                AddErrorIfNull(model.NitrogenProductPrice, nitrogenProductPriceKey, Resource.lblEnterAValidNumber);
                if (model.NitrogenProductPrice.HasValue && (model.NitrogenProductPrice < 0 || model.NitrogenProductPrice > 99999999))
                {
                    ModelState.AddModelError(nitrogenProductPriceKey, string.Format(Resource.MsgEnterValueInBetween, Resource.lblNitrogenProductPrice.ToLower(), 0, 99999999));
                }
                ReplaceModelStateError(
   ModelState,
   nitrogenProductPriceKey,
   string.Format(Resource.MsgEnterValueInBetween, Resource.lblNitrogenProductPrice.ToLower(), 0, 99999999));
            }
            else
            {
                string nitrogenPriceKey = "NitrogenPrice";
                AddErrorIfNull(model.NitrogenPrice, nitrogenPriceKey, Resource.lblEnterAValidNumber);
                if (model.NitrogenPrice.HasValue && (model.NitrogenPrice < 0 || model.NitrogenPrice > 999999))
                {
                    ModelState.AddModelError(nitrogenPriceKey, string.Format(Resource.MsgEnterValueInBetween, Resource.lblNitrogenPrice.ToLower(), 0, 999999));
                }
                ReplaceModelStateError(
   ModelState,
   nitrogenPriceKey,
   string.Format(Resource.MsgEnterValueInBetween, Resource.lblNitrogenPrice.ToLower(), 0, 999999));
            }
        }

        [HttpGet("UpdatePhosphorusPriceQuestion/{sid?}")]
        public async Task<IActionResult> UpdatePhosphorusPriceQuestion(string? sid)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} UpdatePhosphorusPriceQuestion() action called");
            MannerEstimationStep36ViewModel? model = _mannerEstimationLogic.GetMannerEstimationStep36();
            if (model == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in UpdatePhosphorusPriceQuestion() action");
                return RedirectToDashboard();
            }
            BindMannerFarmNameAndIdOnNavigation(sid);
            BindSessionIdInViewBeg(sid);
            int mannerEstimationId = Convert.ToInt32(_mannerEstimationProtector.Unprotect(model.EncryptedMannerEstimateId));
            (MannerEstimation? mannerEstimation, Error? error) = await _mannerEstimationLogic.FetchMannerEstimateById(mannerEstimationId);
            if (!string.IsNullOrWhiteSpace(error?.Message) && mannerEstimation == null)
            {
                TempData[_nutrientProductErrorKey] = error.Message;
                return RedirectToAction("NutrientProduct", new { sid = sid, q = model.EncryptedMannerEstimateId });
            }
            if (!model.UpdatePhosphorusPriceQuestion.HasValue)
            {
                model.UpdatePhosphorusPriceQuestion = mannerEstimation.IsPhosphatePriceBasedOnNutrientPrice ? (int)NMP.Commons.Enums.UpdateNutrientPriceQuestion.UpdateByNutrientPrice : (int)NMP.Commons.Enums.UpdateNutrientPriceQuestion.UpdateByProductPrice;

                _mannerEstimationLogic.SetMannerEstimationStep36(model);
            }
            return View(model);

        }

        [HttpPost("UpdatePhosphorusPriceQuestion/{sessionId?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdatePhosphorusPriceQuestion([FromRoute] string? sessionId, MannerEstimationStep36ViewModel model)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog}  UpdatePhosphorusPriceQuestion() post action called");
            AddErrorIfNull(model.UpdatePhosphorusPriceQuestion, "UpdatePhosphorusPriceQuestion", Resource.MsgSelectAnOptionBeforeContinuing);

            BindMannerFarmNameAndIdOnNavigation(sessionId);
            BindSessionIdInViewBeg(sessionId);
            MannerEstimationStep36ViewModel mannerEstimationStep36ViewModel = _mannerEstimationLogic.GetMannerEstimationStep36();
            if (mannerEstimationStep36ViewModel == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in UpdatePhosphorusPriceQuestion() action");
                return RedirectToDashboard();
            }
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            model.MannerEstimateId = Convert.ToInt32(_mannerEstimationProtector.Unprotect(mannerEstimationStep36ViewModel.EncryptedMannerEstimateId));
            _mannerEstimationLogic.SetMannerEstimationStep36(model);
            return RedirectToAction("UpdatePhosphorusPrice", new { sid = sessionId });
        }
        [HttpGet("UpdatePhosphorusPrice/{sid?}")]
        public async Task<IActionResult> UpdatePhosphorusPrice(string? sid)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} UpdatePhosphorusPrice() action called");
            MannerEstimationStep37ViewModel? model = await _mannerEstimationLogic.GetMannerEstimationStep37();
            if (model == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in UpdatePhosphorusPrice() action");
                return RedirectToDashboard();
            }
            BindSessionIdInViewBeg(sid);
            BindMannerFarmNameAndIdOnNavigation(sid);
            return View(model);

        }

        [HttpPost("UpdatePhosphorusPrice/{sessionId?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdatePhosphorusPrice([FromRoute] string? sessionId, MannerEstimationStep37ViewModel model)
        {
            string phosphorusProductPriceKey = "PhosphorusProductPrice";
            _logger.LogTrace($"{_mannerEstimationControllerForLog}  UpdatePhosphorusPrice() post action called");

            BindMannerFarmNameAndIdOnNavigation(sessionId);
            MannerEstimationStep37ViewModel? mannerEstimationStep37ViewModel = await _mannerEstimationLogic.GetMannerEstimationStep37();
            if (mannerEstimationStep37ViewModel == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in UpdatePhosphorusPrice() action");
                return RedirectToDashboard();
            }
            ValidatePhosphorusPrice(model, phosphorusProductPriceKey, mannerEstimationStep37ViewModel);
            BindSessionIdInViewBeg(sessionId);
            if (!ModelState.IsValid)
            {
                if (mannerEstimationStep37ViewModel.UpdatePhosphorusPriceQuestion == (int)NMP.Commons.Enums.UpdateNutrientPriceQuestion.UpdateByProductPrice)
                {
                    mannerEstimationStep37ViewModel.PhosphorusProductPrice = model.PhosphorusProductPrice;
                }
                else
                {
                    mannerEstimationStep37ViewModel.PhosphorusPrice = model.PhosphorusPrice;
                }
                return View(mannerEstimationStep37ViewModel);
            }

            model.MannerEstimateId = Convert.ToInt32(_mannerEstimationProtector.Unprotect(mannerEstimationStep37ViewModel.EncryptedMannerEstimateId));
            await _mannerEstimationLogic.SetMannerEstimationStep37(model);
            (MannerEstimation? mannerEstimation, Error? error) = await _mannerEstimationLogic.UpdateMannerEstimation(model.MannerEstimateId);
            if (!string.IsNullOrWhiteSpace(error?.Message))
            {
                TempData["PhosphorusPriceError"] = error.Message;
                return View(model);
            }
            string successMsg = Resource.lblNutrientPricesAndFinancialValueUpdated;

            return await RedirectToResultWithSuccessValues(mannerEstimation.ID.Value, successMsg, "FinancialValue");
        }

        private void ValidatePhosphorusPrice(MannerEstimationStep37ViewModel model, string phosphorusProductPriceKey, MannerEstimationStep37ViewModel mannerEstimationStep37ViewModel)
        {
            if (mannerEstimationStep37ViewModel.UpdatePhosphorusPriceQuestion == (int)NMP.Commons.Enums.UpdateNutrientPriceQuestion.UpdateByProductPrice)
            {
                AddErrorIfNull(model.PhosphorusProductPrice, "PhosphorusProductPrice", Resource.lblEnterAValidNumber);
                if (model.PhosphorusProductPrice.HasValue && (model.PhosphorusProductPrice < 0 || model.PhosphorusProductPrice > 99999999))
                {
                    ModelState.AddModelError("NitrogenProductPrice", string.Format(Resource.MsgEnterValueInBetween, Resource.lblNitrogenProductPrice.ToLower(), 0, 99999999));
                }
                ReplaceModelStateError(
                ModelState,
                phosphorusProductPriceKey,
                string.Format(Resource.MsgEnterValueInBetween,
                    Resource.lblNitrogenProductPrice.ToLower(), 0, 99999999));

            }
            else
            {
                string phosphorusPriceKey = "PhosphorusPrice";
                AddErrorIfNull(model.PhosphorusPrice, phosphorusPriceKey, Resource.lblEnterAValidNumber);
                if (model.PhosphorusPrice.HasValue && (model.PhosphorusPrice < 0 || model.PhosphorusPrice > 999999))
                {
                    ModelState.AddModelError(phosphorusPriceKey, string.Format(Resource.MsgEnterValueInBetween, Resource.lblNitrogenPrice.ToLower(), 0, 999999));
                }
                ReplaceModelStateError(
    ModelState,
    phosphorusPriceKey,
    string.Format(Resource.MsgEnterValueInBetween, Resource.lblPhosphorusPrice.ToLower(), 0, 999999));
            }
        }

        [HttpGet("UpdatePotashPriceQuestion/{sid?}")]
        public async Task<IActionResult> UpdatePotashPriceQuestion(string? sid)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} UpdatePhosphorusPriceQuestion() action called");
            BindMannerFarmNameAndIdOnNavigation(sid);
            BindSessionIdInViewBeg(sid);
            MannerEstimationStep38ViewModel? model = _mannerEstimationLogic.GetMannerEstimationStep38();
            if (model == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in UpdatePotashPriceQuestion() action");
                return RedirectToDashboard();
            }
            int mannerEstimationId = Convert.ToInt32(_mannerEstimationProtector.Unprotect(model.EncryptedMannerEstimateId));
            (MannerEstimation? mannerEstimation, Error? error) = await _mannerEstimationLogic.FetchMannerEstimateById(mannerEstimationId);
            if (!string.IsNullOrWhiteSpace(error?.Message) && mannerEstimation == null)
            {
                TempData[_nutrientProductErrorKey] = error.Message;
                return RedirectToAction("NutrientProduct", new { sid = sid, q = model.EncryptedMannerEstimateId });
            }
            if (!model.UpdatePotashPriceQuestion.HasValue)
            {
                model.UpdatePotashPriceQuestion = mannerEstimation.IsPotashPriceBasedOnNutrientPrice ? (int)NMP.Commons.Enums.UpdateNutrientPriceQuestion.UpdateByNutrientPrice : (int)NMP.Commons.Enums.UpdateNutrientPriceQuestion.UpdateByProductPrice;
                _mannerEstimationLogic.SetMannerEstimationStep38(model);
            }
            return View(model);

        }

        [HttpPost("UpdatePotashPriceQuestion/{sessionId?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdatePotashPriceQuestion([FromRoute] string? sessionId, MannerEstimationStep38ViewModel model)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog}  UpdatePotashPriceQuestion() post action called");
            AddErrorIfNull(model.UpdatePotashPriceQuestion, "UpdatePotashPriceQuestion", Resource.MsgSelectAnOptionBeforeContinuing);
            BindMannerFarmNameAndIdOnNavigation(sessionId);
            BindSessionIdInViewBeg(sessionId);
            MannerEstimationStep38ViewModel? mannerEstimationStep38ViewModel = _mannerEstimationLogic.GetMannerEstimationStep38();
            if (mannerEstimationStep38ViewModel == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in UpdatePotashPriceQuestion() action");
                return RedirectToDashboard();
            }
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            model.MannerEstimateId = Convert.ToInt32(_mannerEstimationProtector.Unprotect(mannerEstimationStep38ViewModel.EncryptedMannerEstimateId));
            _mannerEstimationLogic.SetMannerEstimationStep38(model);
            return RedirectToAction("UpdatePotashPrice", new { sid = sessionId });
        }
        [HttpGet("UpdatePotashPrice/{sid?}")]
        public async Task<IActionResult> UpdatePotashPrice(string? sid)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} UpdatePotashPrice() action called");
            MannerEstimationStep39ViewModel? model = await _mannerEstimationLogic.GetMannerEstimationStep39();
            if (model == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in UpdatePotashPrice() action");
                return RedirectToDashboard();
            }
            BindSessionIdInViewBeg(sid);
            BindMannerFarmNameAndIdOnNavigation(sid);
            return View(model);

        }

        [HttpPost("UpdatePotashPrice/{sessionId?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdatePotashPrice([FromRoute] string? sessionId, MannerEstimationStep39ViewModel model)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog}  UpdatePotashPrice() post action called");

            MannerEstimationStep39ViewModel? mannerEstimationStep39ViewModel = await _mannerEstimationLogic.GetMannerEstimationStep39();
            if (mannerEstimationStep39ViewModel == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in UpdatePotashPrice() action");
                return RedirectToDashboard();
            }
            ValidatePotashPrice(model, mannerEstimationStep39ViewModel);
            BindMannerFarmNameAndIdOnNavigation(sessionId);
            BindSessionIdInViewBeg(sessionId);

            if (!ModelState.IsValid)
            {
                if (mannerEstimationStep39ViewModel.UpdatePotashPriceQuestion == (int)NMP.Commons.Enums.UpdateNutrientPriceQuestion.UpdateByProductPrice)
                {
                    mannerEstimationStep39ViewModel.PotashProductPrice = model.PotashProductPrice;
                }
                else
                {
                    mannerEstimationStep39ViewModel.PotashPrice = model.PotashPrice;
                }
                return View(mannerEstimationStep39ViewModel);
            }

            model.MannerEstimateId = Convert.ToInt32(_mannerEstimationProtector.Unprotect(mannerEstimationStep39ViewModel.EncryptedMannerEstimateId));
            await _mannerEstimationLogic.SetMannerEstimationStep39(model);
            (MannerEstimation? mannerEstimation, Error? error) = await _mannerEstimationLogic.UpdateMannerEstimation(model.MannerEstimateId);
            if (!string.IsNullOrWhiteSpace(error?.Message))
            {
                TempData["PotashPriceError"] = error.Message;
                return View(model);
            }

            string successMsg = Resource.lblNutrientPricesAndFinancialValueUpdated;

            return await RedirectToResultWithSuccessValues(mannerEstimation.ID.Value, successMsg, "FinancialValue");

        }

        private async Task<IActionResult> RedirectToResultWithSuccessValues(int mannerEstimateId, string succesMsg, string tabId)
        {
            (string sessionId, MannerEstimationViewModel? mannerEstimationViewModel) = await BindDataWithNewSessionId(mannerEstimateId);

            _mannerEstimationLogic.SetMannerEstimationToSession(mannerEstimationViewModel);
            return await Task.FromResult(RedirectToAction(actionName: _mannerEstimationResultKey,
                       controllerName: _mannerEstimationKey, routeValues: new
                       {
                           q = _mannerEstimationProtector.Protect(mannerEstimateId.ToString()),
                           r = _mannerEstimationProtector.Protect(Resource.lblTrue),
                           s = _mannerEstimationProtector.Protect(succesMsg),
                           sid = sessionId,
                       }, fragment: tabId));
        }

        private void ValidatePotashPrice(MannerEstimationStep39ViewModel model, MannerEstimationStep39ViewModel mannerEstimationStep39ViewModel)
        {
            string potashProductPriceKey = "PotashProductPrice";
            if (mannerEstimationStep39ViewModel.UpdatePotashPriceQuestion == (int)NMP.Commons.Enums.UpdateNutrientPriceQuestion.UpdateByProductPrice)
            {
                AddErrorIfNull(model.PotashProductPrice, potashProductPriceKey, Resource.lblEnterAValidNumber);
                if (model.PotashProductPrice.HasValue && (model.PotashProductPrice < 0 || model.PotashProductPrice > 99999999))
                {
                    ModelState.AddModelError(potashProductPriceKey, string.Format(Resource.MsgEnterValueInBetween, Resource.lblNitrogenProductPrice.ToLower(), 0, 99999999));
                }
                ReplaceModelStateError(
                ModelState,
                potashProductPriceKey,
                string.Format(Resource.MsgEnterValueInBetween,
                Resource.lblPotashProductPrice.ToLower(), 0, 99999999));

            }
            else
            {
                string potashPriceKey = "PotashPrice";
                AddErrorIfNull(model.PotashPrice, potashPriceKey, Resource.lblEnterAValidNumber);
                if (model.PotashPrice.HasValue && (model.PotashPrice < 0 || model.PotashPrice > 999999))
                {
                    ModelState.AddModelError(potashPriceKey, string.Format(Resource.MsgEnterValueInBetween, Resource.lblNitrogenPrice.ToLower(), 0, 999999));
                }

                ReplaceModelStateError(
                ModelState,
                potashPriceKey,
                string.Format(Resource.MsgEnterValueInBetween, Resource.lblPotashPrice.ToLower(), 0, 999999));

            }
        }
        private void ReplaceModelStateError(ModelStateDictionary modelState, string key, string numericErrorMessage)
        {
            if (!modelState.IsValid && modelState.ContainsKey(key))
            {
                var error = modelState[key]?.Errors.FirstOrDefault()?.ErrorMessage;

                if (string.IsNullOrEmpty(error))
                    return;


                if (error.Equals(string.Format(Resource.lblEnterNumericValue, ModelState[key].RawValue, key)))
                {
                    modelState[key].Errors.Clear();
                    modelState.AddModelError(key, numericErrorMessage);
                }

            }
        }
        private async Task<(int?, int?)> GetUpdatingEstimationAndApplicationId(string? encryptedEstimateId, string? encryptedApplicationId)
        {
            int? updatingEstimateId = !string.IsNullOrWhiteSpace(encryptedEstimateId) ? Convert.ToInt32(_mannerEstimationProtector.Unprotect(encryptedEstimateId)) : null;

            int? updatingApplicationId = !string.IsNullOrWhiteSpace(encryptedApplicationId) ? Convert.ToInt32(_mannerEstimationProtector.Unprotect(encryptedApplicationId)) : null;

            return (updatingEstimateId, updatingApplicationId);
        }

        private async Task<(TModel, Error?)> NitrogenApplicationLimitWarningMessage<TModel>(TModel model, int? mannerEstimationId, int? mannerAppId)
    where TModel : MannerEstimationNWarningViewModel
        {
            Error? error = null;

            (model, error) = await NFieldLimitWarningMessage(model, mannerEstimationId, mannerAppId);
            (model, error) = await NitrogenLimitWarningMessage(model, mannerEstimationId, mannerAppId);
            return (model, error);
        }

        private async Task<(TModel, Error?)> NFieldLimitWarningMessage<TModel>(TModel model, int? mannerEstimationId, int? mannerAppId) //mannerEstimationId will be null for new application and will have value for updated application and add another application
    where TModel : MannerEstimationNWarningViewModel
        {
            if (model.IsWithinNVZ == false || model.IsWithinNVZ == null)
            {
                return (model, null);
            }
            Error? error = null;
            decimal defaultNitrogen = 0;
            (ManureType? manureType, error) = await _mannerLogic.FetchManureTypeByManureTypeId(model.ManureTypeId.Value);
            if (string.IsNullOrWhiteSpace(error?.Message))
            {
                defaultNitrogen = manureType?.TotalN ?? 0;
            }

            List<WarningResponse> warningList = await _warningLogic.FetchAllWarningAsync();

            if (!model.ApplicationRate.HasValue || !model.ApplicationDate.HasValue)
            {
                return (model, error);
            }

            decimal currentApplicationNitrogen = defaultNitrogen * model.ApplicationRate.Value;

            // Warning excel sheet row 2: >250 kg/ha total N in last 365 days (non green-compost manures)
            if (model.ManureTypeId != (int)NMP.Commons.Enums.ManureTypes.GreenCompost &&
                model.ManureTypeId != (int)NMP.Commons.Enums.ManureTypes.GreenFoodCompost)
            {
                error = await CheckNFieldLimit250(model, warningList, currentApplicationNitrogen, mannerEstimationId, mannerAppId);
            }

            bool isScotland = model.CountryId == (int)NMP.Commons.Enums.FarmCountry.Scotland;
            bool isCompost = model.ManureTypeId == (int)NMP.Commons.Enums.ManureTypes.GreenCompost ||
                              model.ManureTypeId == (int)NMP.Commons.Enums.ManureTypes.GreenFoodCompost;

            if (isScotland || isCompost)
            {
                error = await CheckCompostAndScotlandLimits(model, warningList, currentApplicationNitrogen, isScotland, isCompost, mannerEstimationId, mannerAppId);
            }

            return (model, error);
        }

        private async Task<(TModel, Error?)> NitrogenLimitWarningMessage<TModel>(TModel model, int? mannerEstimationId, int? mannerAppId) //mannerEstimationId will be null for new application and will have value for updated application and add another application
    where TModel : MannerEstimationNWarningViewModel
        {
            Error? error = null;
            if (!(Functions.IsOtherManureType(model.ManureTypeId)))
            {
                (model, error) = await IsEndClosedPeriodFebruaryWarningMessage(model, mannerEstimationId, mannerAppId);

            }
            if (!(Functions.IsOtherManureType(model.ManureTypeId)))
            {
                (model, error) = await IsClosedPeriodStartAndEndFebExceedNRateException(model, mannerEstimationId, mannerAppId);

            }
            return (model, error);
        }
        private async Task<(TModel, Error?)> IsClosedPeriodStartAndEndFebExceedNRateException<TModel>(TModel model, int? mannerEstimationId, int? mannerAppId) where TModel : MannerEstimationNWarningViewModel
        {
            Error? error = null;
            (ManureType? manureType, error) = await _mannerLogic.FetchManureTypeByManureTypeId(model.ManureTypeId ?? 0);
            bool isHighReadilyAvailableNitrogen = false;
            if (error == null)
            {
                isHighReadilyAvailableNitrogen = manureType?.HighReadilyAvailableNitrogen ?? false;
            }

            bool isFieldIsInNVZ = model.IsWithinNVZ ?? false;

            if (!(model.IsFarmOrganic.Value && isHighReadilyAvailableNitrogen && isFieldIsInNVZ))
            {
                return (model, error);
            }

            await ApplyClosedPeriodEndFebWarningsAsync(model, mannerEstimationId, mannerAppId);

            return (model, error);
        }

        private async Task<(TModel, Error?)> ApplyClosedPeriodEndFebWarningsAsync<TModel>(TModel model, int? mannerEstimationId, int? mannerAppId) where TModel : MannerEstimationNWarningViewModel
        {
            Error? error = null;
            HashSet<int> cropTypeIdsForTrigger = WarningWithinPeriod.FilteredCropForWarning();
            HashSet<int> brassicaCrops = WarningWithinPeriod.BrassicaCrops();

            int cropTypeId = model.CropTypeId ?? 0;
            int harvestYear = GetHarvestYearFromApplicationDate(model.ApplicationDate ?? DateTime.SpecifyKind(DateTime.MinValue, DateTimeKind.Utc));
            DateTime endDateFebruary = new DateTime((harvestYear), 3, 1, 0, 0, 0, DateTimeKind.Utc).AddDays(-1);
            DateTime endOfOctober = new DateTime((harvestYear) - 1, 10, 31, 0, 0, 0, DateTimeKind.Utc);

            decimal totalNitrogen = 0;
            (ManureType? manureType, error) = await _mannerLogic.FetchManureTypeByManureTypeId(model.ManureTypeId.Value);
            if (string.IsNullOrWhiteSpace(error?.Message))
            {
                totalNitrogen = manureType?.TotalN ?? 0;
            }


            // warning excel sheet row no. 15
            if (model.CropTypeId == (int)NMP.Commons.Enums.CropTypes.Grass && model.CountryId == (int)NMP.Commons.Enums.FarmCountry.England)
            {
                await ApplyGrassWarningAsync(model, mannerEstimationId, mannerAppId, endOfOctober, totalNitrogen);
            }

            // warning excel sheet row no. 13
            if ((cropTypeId == (int)NMP.Commons.Enums.CropTypes.Asparagus || cropTypeId == (int)NMP.Commons.Enums.CropTypes.BulbOnions || cropTypeId == (int)NMP.Commons.Enums.CropTypes.SaladOnions)
                && model.CountryId == (int)NMP.Commons.Enums.FarmCountry.England)
            {
                await ApplyAllumWarningAsync(model, mannerEstimationId, mannerAppId, endDateFebruary, totalNitrogen);
            }

            // wales warning
            if (cropTypeIdsForTrigger.Contains(cropTypeId) && model.CountryId == (int)NMP.Commons.Enums.FarmCountry.Wales)
            {
                await ApplyAllumWarningAsync(model, mannerEstimationId, mannerAppId, endDateFebruary, totalNitrogen);
            }

            // warning excel sheet row no. 14
            if (brassicaCrops.Contains(cropTypeId) && model.CountryId == (int)NMP.Commons.Enums.FarmCountry.England)
            {
                await ApplyBrassicaWarningAsync(model, mannerEstimationId, mannerAppId, endDateFebruary, totalNitrogen);
            }

            // warning excel sheet row no. 16
            if (cropTypeId == (int)NMP.Commons.Enums.CropTypes.WinterOilseedRape && model.CountryId == (int)NMP.Commons.Enums.FarmCountry.England)
            {
                await ApplyWinterOilseedRapeWarningAsync(model, mannerEstimationId, mannerAppId, endOfOctober, totalNitrogen);
            }
            return (model, error);
        }

        private async Task ApplyWinterOilseedRapeWarningAsync<TModel>(TModel model, int? mannerEstimationId, int? mannerAppId, DateTime endOfOctober, decimal totalNitrogen) where TModel : MannerEstimationNWarningViewModel
        {
            var (startDate, _) = GetClosedPeriodDates(model.ClosedPeriod, model.ApplicationDate.Value);
            bool isWithinDateRange = WarningWithinPeriod.IsApplicationDateWithinDateRange(model.ApplicationDate, startDate, endOfOctober);
            if (!isWithinDateRange)
            {
                return;
            }

            decimal? currentNitrogen = totalNitrogen * model.ApplicationRate;
            (decimal totalN, _) = await _mannerEstimationLogic.FetchTotalNByMannerEstimationIdAppDate(mannerEstimationId ?? 0, startDate, endOfOctober, mannerAppId);

            if (currentNitrogen + totalN > 150)
            {
                List<WarningResponse> warningList = await _warningLogic.FetchAllWarningAsync();
                ApplyWarning(model, warningList, NMP.Commons.Enums.WarningKey.HighNOrganicManureMaxRateOSR.ToString(), Resource.lblHighNOrganicManureMaxRateOSR);
            }
        }

        private async Task ApplyBrassicaWarningAsync<TModel>(TModel model, int? mannerEstimationId, int? mannerAppId, DateTime endDateFebruary, decimal totalNitrogen) where TModel : MannerEstimationNWarningViewModel
        {
            var (startDate, _) = GetClosedPeriodDates(model.ClosedPeriod, model.ApplicationDate.Value);
            bool isWithinDateRange = WarningWithinPeriod.IsApplicationDateWithinDateRange(model.ApplicationDate, startDate, endDateFebruary);
            if (!isWithinDateRange)
            {
                return;
            }

            (decimal totalN, Error? error) = await _mannerEstimationLogic.FetchTotalNByMannerEstimationIdAppDate(mannerEstimationId ?? 0, startDate, endDateFebruary, mannerAppId);

            decimal nitrogenWithin4Weeks = 0;
            if (!string.IsNullOrWhiteSpace(model.EncryptedMannerEstimateId))
            {

                (nitrogenWithin4Weeks, error) = await _mannerEstimationLogic.FetchTotalNByMannerEstimationIdAppDate(
                    mannerEstimationId ?? 0, model.ApplicationDate.Value.AddDays(-27), model.ApplicationDate.Value, mannerAppId);
            }

            decimal? currentNitrogen = totalNitrogen * model.ApplicationRate;
            if (currentNitrogen != null && (currentNitrogen > 50 || currentNitrogen + totalN > 150 || (nitrogenWithin4Weeks > 0)))
            {
                List<WarningResponse> warningList = await _warningLogic.FetchAllWarningAsync();
                ApplyWarning(model, warningList, NMP.Commons.Enums.WarningKey.HighNOrganicManureMaxRateWeeks.ToString(), Resource.lblHighNOrganicManureMaxRateWeeks);
            }
        }



        private async Task ApplyAllumWarningAsync<TModel>(TModel model, int? mannerEstimationId, int? mannerAppId, DateTime endDateFebruary, decimal totalNitrogen) where TModel : MannerEstimationNWarningViewModel
        {
            var (startDate, _) = GetClosedPeriodDates(model.ClosedPeriod, model.ApplicationDate.Value);
            bool isWithinDateRange = WarningWithinPeriod.IsApplicationDateWithinDateRange(model.ApplicationDate, startDate, endDateFebruary);
            if (!isWithinDateRange)
            {
                return;
            }

            decimal? currentNitrogen = totalNitrogen * model.ApplicationRate;
            (decimal totalN, _) = await _mannerEstimationLogic.FetchTotalNByMannerEstimationIdAppDate(mannerEstimationId ?? 0, startDate, endDateFebruary, mannerAppId);

            if (currentNitrogen + totalN > 150)
            {
                List<WarningResponse> warningList = await _warningLogic.FetchAllWarningAsync();
                ApplyWarning(model, warningList, NMP.Commons.Enums.WarningKey.HighNOrganicManureMaxRate.ToString(), Resource.lblHighNOrganicManureMaxRate);
            }
        }

        private async Task ApplyGrassWarningAsync<TModel>(TModel model, int? mannerEstimationId, int? mannerAppId, DateTime endOfOctober, decimal totalNitrogen) where TModel : MannerEstimationNWarningViewModel
        {
            var (startDate, _) = GetClosedPeriodDates(model.ClosedPeriod, model.ApplicationDate.Value);
            bool isWithinDateRange = WarningWithinPeriod.IsApplicationDateWithinDateRange(model.ApplicationDate, startDate, endOfOctober);
            if (!isWithinDateRange)
            {
                return;
            }

            (decimal totalN, _) = await _mannerEstimationLogic.FetchTotalNByMannerEstimationIdAppDate(mannerEstimationId ?? 0, startDate, endOfOctober, mannerAppId);

            decimal? currentNitrogen = totalNitrogen * model.ApplicationRate;
            if (currentNitrogen != null && (currentNitrogen > 40 || currentNitrogen + totalN > 150))
            {
                List<WarningResponse> warningList = await _warningLogic.FetchAllWarningAsync();
                ApplyWarning(model, warningList, NMP.Commons.Enums.WarningKey.HighNOrganicManureMaxRateGrass.ToString(), Resource.lblHighNOrganicManureMaxRateGrass);
            }
        }



        private async Task<(TModel, Error?)> IsEndClosedPeriodFebruaryWarningMessage<TModel>(TModel model, int? mannerEstimationId, int? mannerAppId) where TModel : MannerEstimationNWarningViewModel
        {

            var warningList = await _warningLogic.FetchAllWarningAsync();

            bool isSlurry = Functions.IsSlurry(model.ManureTypeId);
            bool isPoultry = Functions.IsPoultryManure(model.ManureTypeId);


            if (model.CountryId != (int)NMP.Commons.Enums.FarmCountry.Scotland)
            {
                return await HandleNonScotland(model, model.ClosedPeriod, isSlurry, isPoultry, warningList);
            }

            return await HandleScotland(model, mannerEstimationId, mannerAppId, model.ClosedPeriod, isPoultry, warningList);
        }
        private static async Task<(TModel, Error?)> HandleNonScotland<TModel>(TModel model, string? closedPeriod, bool isSlurry, bool isPoultry, List<WarningResponse> warningList) where TModel : MannerEstimationNWarningViewModel
        {
            Error? error = null;
            if (!IsWithinClosedPeriodAndFeb(model.ApplicationDate, closedPeriod))
                return (model, error);

            if (isSlurry && model.ApplicationRate > 30)
            {
                ApplyWarning(model, warningList, NMP.Commons.Enums.WarningKey.SlurryMaxRate.ToString(), Resource.lblEndClosedPeriodEndFeb);
            }

            if (isPoultry && model.ApplicationRate > 8)
            {
                ApplyWarning(model, warningList, NMP.Commons.Enums.WarningKey.PoultryManureMaxApplicationRate.ToString(), Resource.lblEndClosedPeriodEndFeb);
            }

            return (model, error);
        }
        private async Task<(TModel, Error?)> HandleScotland<TModel>(TModel model, int? mannerEstimationId, int? mannerAppId, string closedPeriod, bool isPoultry, List<WarningResponse> warningList) where TModel : MannerEstimationNWarningViewModel
        {
            Error? error = null;
            (ManureType? manureType, error) = await _mannerLogic.FetchManureTypeByManureTypeId(model.ManureTypeId ?? 0);

            bool isRanExceptPoultry =
                (manureType.HighReadilyAvailableNitrogen ?? false) && !isPoultry;

            if (!model.ApplicationDate.HasValue ||
                string.IsNullOrWhiteSpace(closedPeriod) ||
                !closedPeriod.Contains("to"))
                return (model, error);

            var parts = closedPeriod.Split(" to ", StringSplitOptions.TrimEntries);
            if (parts.Length != 2)
                return (model, error);

            DateTime applicationDate = model.ApplicationDate.Value;
            int year = applicationDate.Year;

            DateTime closedStartDate = DateTime.ParseExact($"{parts[0]} {year}", "d MMMM yyyy", CultureInfo.InvariantCulture);

            // Feb window
            string period = $"{parts[1]} to 14 February";
            var (febStart, febEnd) =
                GetClosedPeriodDates(period, applicationDate);

            // 28-day pre-closed window
            DateTime preStart = closedStartDate.AddDays(-28);
            DateTime preEnd = closedStartDate.AddDays(-1);

            bool isInFebPeriod = WarningWithinPeriod.IsApplicationDateWithinDateRange(applicationDate, febStart, febEnd);


            bool isInPreClosedPeriod =
                applicationDate >= preStart && applicationDate <= preEnd;

            if (!isInFebPeriod && !isInPreClosedPeriod)
                return (model, error);

            DateTime startDate = isInFebPeriod ? febStart : preStart;
            DateTime endDate = isInFebPeriod ? febEnd : preEnd;

            var (totalApplicationRate, _) =
                await _mannerEstimationLogic.FetchTotalApplicationRateByDateRange(
                    mannerEstimationId ?? 0,
                    startDate.ToString(_dateStringLiteral),
                    endDate.ToString(_dateStringLiteral),
                    mannerAppId, isPoultry);

            totalApplicationRate = model.ApplicationRate + totalApplicationRate ?? 0;

            await ApplyWarningsRanAndPoultryTotalRateLimit(
                model,
                warningList,
                isRanExceptPoultry,
                totalApplicationRate,
                isPoultry, isInFebPeriod);
            return (model, error);

        }


        private static async Task<(TModel, Error?)> ApplyWarningsRanAndPoultryTotalRateLimit<TModel>(TModel model, List<WarningResponse> warningList, bool isRanExceptPoultry, decimal? totalApplicationRate, bool isPoultry, bool isInFebPeriod) where TModel : MannerEstimationNWarningViewModel
        {
            Error? error = null;
            if (isRanExceptPoultry && totalApplicationRate > 30)
            {
                string warningKey = isInFebPeriod ? NMP.Commons.Enums.WarningKey.SlurryMaxRate.ToString() : NMP.Commons.Enums.WarningKey.Slurry4WeekPriorToClosedPeriodStart.ToString();
                ApplyWarning(model, warningList, warningKey, Resource.lblEndClosedPeriodEndFeb);
            }

            if (isPoultry && totalApplicationRate > 5)
            {
                string warningKey = isInFebPeriod ? NMP.Commons.Enums.WarningKey.PoultryManureMaxApplicationRate.ToString() : NMP.Commons.Enums.WarningKey.Poultry4WeekPriorToClosedPeriodStart.ToString();
                ApplyWarning(model, warningList, warningKey, Resource.lblEndClosedPeriodEndFeb);
            }
            return (model, error);
        }

        private static bool IsWithinClosedPeriodAndFeb(DateTime? applicationDate, string? closedPeriod)
        {
            if (!applicationDate.HasValue)
                return false;

            return WarningWithinPeriod.CheckEndClosedPeriodAndFebruary(applicationDate.Value, closedPeriod) == true;
        }

        private async Task<Error?> CheckCompostAndScotlandLimits<TModel>(
            TModel model,
            List<WarningResponse> warningList,
            decimal currentApplicationNitrogen,
            bool isScotland,
            bool isCompost, int? mannerEstimationId, int? mannerAppId)
            where TModel : MannerEstimationNWarningViewModel
        {
            Error? error;

            var cropTypeIdsForTrigger = new HashSet<int>
            {
                (int)NMP.Commons.Enums.CropTypes.CiderApples,
                (int)NMP.Commons.Enums.CropTypes.CulinaryApples,
                (int)NMP.Commons.Enums.CropTypes.DessertApples,
                (int)NMP.Commons.Enums.CropTypes.Cherries,
                (int)NMP.Commons.Enums.CropTypes.Pears,
                (int)NMP.Commons.Enums.CropTypes.Plums
            };

            int? cropTypeId;
            if (mannerAppId != null)
            {
                MannerEstimationResultResponse? result;
                (result, error) = await _mannerEstimationLogic.FetchMannerApplicationResultById(mannerEstimationId ?? 0);
                cropTypeId = result?.MannerEstimation?.CropTypeID;
            }
            else
            {
                error = null;
                cropTypeId = model.CropTypeId;
            }

            bool isTriggerCrop = cropTypeIdsForTrigger.Contains(cropTypeId ?? 0);

            //pas100 warning for england/wales and scotland
            error = await CheckNFieldLimitPAS100Compost(model, warningList, currentApplicationNitrogen, isCompost, mannerEstimationId, mannerAppId);

            // Warning excel sheet row 4: >500 total N in last 730 days (compost/Scotland, non-trigger crops or Scotland)
            if (!isTriggerCrop || isScotland)
            {
                error = await CheckNFieldLimit500Compost(model, warningList, currentApplicationNitrogen, isScotland, isCompost, mannerEstimationId, mannerAppId);
            }

            // Warning excel sheet row 6: >1000 total N in last 1460 days (trigger crops)
            if (isTriggerCrop)
            {
                error = await CheckNFieldLimit1000CompostMulch(model, warningList, currentApplicationNitrogen, mannerEstimationId, mannerAppId);
            }

            return error;
        }

        private async Task<Error?> CheckNFieldLimit250<TModel>(
            TModel model, List<WarningResponse> warningList, decimal currentApplicationNitrogen, int? mannerEstimationId, int? mannerAppId)
            where TModel : MannerEstimationNWarningViewModel
        {

            var (previousAppliedTotalN, error) = await _mannerEstimationLogic.FetchTotalNBasedByMannerEstimationIdAppDateAndIsGreenCompost(
                mannerEstimationId ?? 0, model.ApplicationDate.Value.AddDays(-364), model.ApplicationDate.Value, false, mannerAppId);

            if (error == null && (previousAppliedTotalN + currentApplicationNitrogen) > 250)
            {
                ApplyWarning(model, warningList, NMP.Commons.Enums.WarningKey.OrganicManureNFieldLimit.ToString(), Resource.lblNFieldLimit);
            }

            return error;
        }

        private async Task<Error?> CheckNFieldLimitPAS100Compost<TModel>(
            TModel model, List<WarningResponse> warningList, decimal currentApplicationNitrogen, bool isCompost, int? mannerEstimationId, int? mannerAppId)
            where TModel : MannerEstimationNWarningViewModel
        {
            decimal previousAppliedTotalN = 0;
            Error? error = null;

            (previousAppliedTotalN, error) = await _mannerEstimationLogic.FetchTotalNBasedByMannerEstimationIdAppDateAndIsGreenCompost(
                    mannerEstimationId ?? 0, model.ApplicationDate.Value.AddDays(-364), model.ApplicationDate.Value, true, mannerAppId);

            if (error != null)
            {
                return error;
            }

            decimal totalN = previousAppliedTotalN + currentApplicationNitrogen;

            if (isCompost && totalN > 250)
            {
                ApplyWarning(model, warningList, NMP.Commons.Enums.WarningKey.OrganicManureNFieldLimitCompostPAS.ToString(), Resource.lblNFieldLimit);
            }

            return error;
        }

        private async Task<Error?> CheckNFieldLimit500Compost<TModel>(
            TModel model, List<WarningResponse> warningList, decimal currentApplicationNitrogen, bool isScotland, bool isCompost, int? mannerEstimationId, int? mannerAppId)
            where TModel : MannerEstimationNWarningViewModel
        {
            decimal previousAppliedTotalN;
            Error? error;

            if (!isScotland)
            {
                (previousAppliedTotalN, error) = await _mannerEstimationLogic.FetchTotalNBasedByMannerEstimationIdAppDateAndIsGreenCompost(
                    mannerEstimationId ?? 0, model.ApplicationDate.Value.AddDays(-729), model.ApplicationDate.Value, true, mannerAppId);
            }
            else
            {
                (previousAppliedTotalN, error) = await _mannerEstimationLogic.FetchTotalNByMannerEstimationIdAppDate(
                    mannerEstimationId ?? 0, model.ApplicationDate.Value.AddDays(-729), model.ApplicationDate.Value, mannerAppId);
            }

            if (error != null)
            {
                return error;
            }

            decimal totalN = previousAppliedTotalN + currentApplicationNitrogen;

            bool isGreenCompostExistIn2Year;
            (isGreenCompostExistIn2Year, error) = await _mannerEstimationLogic.CheckMannerGreenCompostExistanceByDateRange(
                mannerEstimationId ?? 0,
                model.ApplicationDate.Value.AddDays(-729).ToString(_dateStringLiteral),
                model.ApplicationDate.Value.ToString(_dateStringLiteral),
                mannerAppId);

            if ((!isScotland || isGreenCompostExistIn2Year || isCompost) && totalN > 500)
            {
                ApplyWarning(model, warningList, NMP.Commons.Enums.WarningKey.OrganicManureNFieldLimitCompost.ToString(), Resource.lblNFieldLimit);
            }

            return error;
        }

        private async Task<Error?> CheckNFieldLimit1000CompostMulch<TModel>(
            TModel model, List<WarningResponse> warningList, decimal currentApplicationNitrogen, int? mannerEstimationId, int? mannerAppId)
            where TModel : MannerEstimationNWarningViewModel
        {
            var (previousAppliedTotalN, error) = await _mannerEstimationLogic.FetchTotalNBasedByMannerEstimationIdAppDateAndIsGreenCompost(
                mannerEstimationId ?? 0, model.ApplicationDate.Value.AddDays(-1459), model.ApplicationDate.Value, true, mannerAppId);

            if (error == null && (previousAppliedTotalN + currentApplicationNitrogen) > 1000)
            {
                ApplyWarning(model, warningList, NMP.Commons.Enums.WarningKey.OrganicManureNFieldLimitCompostMulch.ToString(), Resource.lblNFieldLimit);
            }

            return error;
        }


        private static void ApplyWarning<TModel>(TModel model, List<WarningResponse> warningList, string warningKey, string warningType)
            where TModel : MannerEstimationNWarningViewModel
        {

            WarningResponse? warning = warningList.FirstOrDefault(x =>
                x.CountryID == model.CountryId &&
                string.Equals(x.WarningKey?.Trim(), warningKey, StringComparison.OrdinalIgnoreCase));

            if (warning != null)
            {
                if (warningType.Equals(Resource.lblNFieldLimit))
                {
                    model.IsOrgManureNfieldLimitWarning = true;
                    model.NFieldLimitWarningHeader = warning.Header;
                    model.NFieldLimitWarningCodeID = warning.WarningCodeID;
                    model.NFieldLimitWarningLevelID = warning.WarningLevelID;
                    model.NFieldLimitWarningPara1 = warning.Para1;
                    model.NFieldLimitWarningPara2 = warning.Para2;
                    model.NFieldLimitWarningPara3 = warning.Para3;
                }
                if (warningType.Equals(Resource.lblEndClosedPeriodEndFeb))
                {
                    model.IsEndClosedPeriodFebruaryWarning = true;
                    model.EndClosedPeriodEndFebWarningHeader = warning.Header;
                    model.EndClosedPeriodEndFebWarningCodeID = warning.WarningCodeID;
                    model.EndClosedPeriodEndFebWarningLevelID = warning.WarningLevelID;
                    model.EndClosedPeriodEndFebWarningPara1 = warning.Para1;
                    model.EndClosedPeriodEndFebWarningPara2 = warning.Para2;
                    model.EndClosedPeriodEndFebWarningPara3 = warning.Para3;
                }
                if (warningType.Equals(Resource.lblHighNOrganicManureMaxRateGrass) || warningType.Equals(Resource.lblHighNOrganicManureMaxRate) || warningType.Equals(Resource.lblHighNOrganicManureMaxRateWeeks) || warningType.Equals(Resource.lblHighNOrganicManureMaxRateOSR))
                {
                    model.IsStartClosedPeriodEndFebWarning = true;
                    model.StartClosedPeriodEndFebWarningHeader = warning.Header;
                    model.StartClosedPeriodEndFebFebWarningCodeID = warning.WarningCodeID;
                    model.StartClosedPeriodEndFebWarningLevelID = warning.WarningLevelID;
                    model.StartClosedPeriodEndFebWarningPara1 = warning.Para1;
                    model.StartClosedPeriodEndFebWarningPara2 = warning.Para2;
                    model.StartClosedPeriodEndFebWarningPara3 = warning.Para3;
                }

            }
        }
        [HttpGet("BindFarmFieldOrCropDataUpdate")]
        public async Task<IActionResult?> BindFarmFieldOrCropDataUpdate(string? q, string? sid = null)//, string? r
        {
            if (!string.IsNullOrWhiteSpace(q))// && !string.IsNullOrWhiteSpace(r)
            {
                int mannerEstimateId = Convert.ToInt32(_mannerEstimationProtector.Unprotect(q));
                Error? error = await _mannerEstimationLogic.BindMannerEstimationDataForUpdate(mannerEstimateId, sid);
                if (!string.IsNullOrWhiteSpace(error?.Message))
                {
                    TempData[_mannerEstimationResultErrorKey] = error.Message;
                    return RedirectToAction(_mannerEstimationResultKey, new
                    {
                        q = q,
                        sid = sid

                    });
                }
                MannerEstimationViewModel? mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession(sid);
                if (mannerEstimationViewModel != null)
                {
                    mannerEstimationViewModel.EncryptedMannerEstimationId = q;
                    _mannerEstimationLogic.SetMannerEstimationToSession(mannerEstimationViewModel);
                }

            }
            return null;
        }
        [HttpGet("UpdateFieldOrCropData")]
        public async Task<IActionResult> UpdateFieldOrCropData(string? sid)
        {
            MannerEstimationViewModel? mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession();

            (MannerEstimation? mannerEstimation, Error? error) = await _mannerEstimationLogic.UpdateFarmFieldAndCropData(mannerEstimationViewModel.MannerEstimationId.Value);
            if (!string.IsNullOrWhiteSpace(error?.Message))
            {
                TempData[_mannerEstimationResultErrorKey] = error.Message;
                return RedirectToAction(_mannerEstimationResultKey, new
                {
                    q = mannerEstimationViewModel.EncryptedMannerEstimationId,
                    sid = sid

                });
            }

            return await RedirectForFieldDataUpdate(sid, mannerEstimation);
        }
        [HttpGet("BindApplicationDetailForUpdate")]
        public async Task<IActionResult?> BindApplicationDetailForUpdate(string? q, string? sid = null)
        {
            if (!string.IsNullOrWhiteSpace(q))
            {
                ViewBag.IsDefault = _mannerEstimationProtector.Protect(true.ToString());
                int mannerEstimateApplicationId = Convert.ToInt32(_mannerEstimationProtector.Unprotect(q));

                Error? error = await _mannerEstimationLogic.BindApplicationDetailForUpdate(mannerEstimateApplicationId);
                if (!string.IsNullOrWhiteSpace(error?.Message))
                {
                    TempData[_mannerEstimationResultErrorKey] = error.Message;
                    return RedirectToAction(_mannerEstimationResultKey, new
                    {
                        q = q,
                        sid = sid

                    });
                }
                MannerEstimationViewModel? mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession();
                if (mannerEstimationViewModel != null)
                {
                    mannerEstimationViewModel.EncryptedMannerEstimationApplicationId = q;
                    mannerEstimationViewModel.EncryptedMannerEstimationId = _mannerEstimationProtector.Protect(mannerEstimationViewModel.MannerEstimationId.ToString());
                    _mannerEstimationLogic.SetMannerEstimationToSession(mannerEstimationViewModel);
                }
            }
            return null;
        }
        [HttpGet("UpdateApplicationData")]
        public async Task<IActionResult> UpdateApplicationData(string? sid)
        {
            MannerEstimationViewModel? mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession();

            (MannerEstimationApplication? mannerEstimationApplication, Error? error) = await _mannerEstimationLogic.UpdateMannerEstimationApplicationData();
            if (!string.IsNullOrWhiteSpace(error?.Message))
            {
                TempData[_mannerEstimationResultErrorKey] = error.Message;
                return RedirectToAction(_mannerEstimationResultKey, new
                {
                    q = mannerEstimationViewModel.EncryptedMannerEstimationId,
                    sid = sid
                });
            }
            (MannerEstimationResultResponse? mannerEstimationResultResponse, error) = await _mannerEstimationLogic.FetchMannerApplicationResultById(mannerEstimationApplication.MannerEstimationID.Value);
            if (!string.IsNullOrWhiteSpace(error?.Message))
            {
                TempData["Error"] = error.Message;
                return RedirectToAction(_mannerHubPageAction, new { sid = sid });
            }

            RemoveMannerEstimationSessionByKey(sid);
            return await RedirectToResult(mannerEstimationApplication, mannerEstimationResultResponse, true);
        }
        [HttpGet("Report")]
        public async Task<IActionResult> Report(string? q, string? sid)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog} Report() action called");
            MannerEstimationReportViewModel model = new MannerEstimationReportViewModel();

            if (!string.IsNullOrWhiteSpace(q))
            {
                int estimateId = Convert.ToInt32(_mannerEstimationProtector.Unprotect(q));
                (MannerEstimationResultResponse? mannerEstimationResultResponse, Error? error) =
                    await _mannerEstimationLogic.FetchMannerApplicationResultById(estimateId);

                if (!string.IsNullOrWhiteSpace(error?.Message))
                {
                    TempData["Error"] = error.Message;
                    return RedirectToAction("MannerEstimationResult", new { sid = sid, q = q });
                }
                BindSessionIdInViewBeg(sid);
                BindMannerFarmNameAndIdOnNavigation(sid);
                var mannerFarm = mannerEstimationResultResponse?.MannerFarm;
                var estimation = mannerEstimationResultResponse?.MannerEstimation;
                var applications = mannerEstimationResultResponse?.MannerEstimationApplication;
                var totalCalculation = mannerEstimationResultResponse?.TotalMannerCalculateNutrient;
                if (estimation != null)
                {
                    int nitrogenValue = applications?.Sum(x => x.NitrogenValue) ?? 0;
                    int p2O5Value = applications?.Sum(x => x.PhosphateValue) ?? 0;
                    int potashValue = applications?.Sum(x => x.PotashValue) ?? 0;
                    ViewBag.TotalValue = nitrogenValue + p2O5Value + potashValue;
                    ViewBag.FarmName = mannerFarm?.Name;
                    ViewBag.PostCode = mannerFarm?.Postcode;
                    ViewBag.EstimateName = mannerEstimationResultResponse?.MannerEstimation?.Name;
                    ViewBag.CountryId = mannerFarm?.CountryID;
                    Country? country = await _mannerLogic.FetchCountryById(mannerFarm?.CountryID ?? 0);
                    if (country != null)
                    {
                        ViewBag.CountryName = country.Name;
                    }

                    model.EncryptedMannerEstimateId = q;
                    model.FarmRB209CountryID = mannerFarm?.CountryID;

                    // Field and crop details
                    model.MannerFieldAndCropDetails.MannerEstimation = estimation;
                    model.MannerFieldAndCropDetails.MannerFarm = mannerFarm;
                    model.TotalMannerCalculateNutrient = totalCalculation;
                }

                if (applications != null && applications.Any())
                {
                    foreach (var application in applications)
                    {
                        //warnings
                        await BindWarnings(model.MannerFieldAndCropDetails, application, model, mannerFarm?.CountryID ?? 0);

                        bool isLiquid = await _mannerEstimationLogic.FetchIsManureLiquid(application.ManureTypeID ?? 0);

                        // Application details
                        model.MannerEstimationApplicationDetails.Add(new MannerEstimationApplicationDetailsViewModel
                        {
                            ID = application.ID,
                            MannerEstimationID = application.MannerEstimationID,
                            ManureTypeID = application.ManureTypeID,
                            ApplicationDate = application.ApplicationDate,
                            N = application.N,
                            P2O5 = application.P2O5,
                            K2O = application.K2O,
                            MgO = application.MgO,
                            SO3 = application.SO3,
                            DryMatterPercent = application.DryMatterPercent,
                            NH4N = application.NH4N,
                            NO3N = application.NO3N,
                            UricAcid = application.UricAcid,
                            ApplicationRate = application.ApplicationRate,
                            AreaSpread = application.AreaSpread,
                            ManureQuantity = application.ManureQuantity,
                            ApplicationMethodID = application.ApplicationMethodID,
                            IncorporationMethodID = application.IncorporationMethodID,
                            IncorporationDelayID = application.IncorporationDelayID,
                            WindspeedID = application.WindspeedID,
                            RainfallWithinSixHoursID = application.RainfallWithinSixHoursID,
                            MoistureID = application.MoistureID,
                            AutumnCropNitrogenUptake = application.AutumnCropNitrogenUptake,
                            EndOfDrainageDate = application.EndOfDrainageDate,
                            RainfallPostApplication = application.RainfallPostApplication,
                            TotalN = application.TotalN,
                            CropAvailableNCurrentCrop = application.CropAvailableNCurrentCrop,
                            NextGrassNitrogenCropCurrentYear = application.NextGrassNitrogenCropCurrentYear,
                            CropAvailableNitrogenFollowingCropYearTwo = application.CropAvailableNitrogenFollowingCropYearTwo,
                            TotalP2O5 = application.TotalP2O5,
                            CropAvailableP2O5 = application.CropAvailableP2O5,
                            TotalSO3 = application.TotalSO3,
                            TotalMgO = application.TotalMgO,
                            TotalK2O = application.TotalK2O,
                            CropAvailableK2O = application.CropAvailableK2O,
                            CropAvailableSO3 = application.CropAvailableSO3,
                            NitrogenUseEfficiency = application.NitrogenUseEfficiency,
                            MineralisedNitrogenLosses = application.MineralisedNitrogenLosses,
                            LostNitrateLosses = application.LostNitrateLosses,
                            LostAmmonia = application.LostAmmonia,
                            LostDenitrified = application.LostDenitrified,
                            NitrogenValue = application.NitrogenValue,
                            PhosphateValue = application.PhosphateValue,
                            PotashValue = application.PotashValue,
                            CreatedOn = application.CreatedOn,
                            CreatedByID = application.CreatedByID,
                            ModifiedOn = application.ModifiedOn,
                            ModifiedByID = application.ModifiedByID,

                            // Display/lookup text fields
                            ManureType = application.ManureType,
                            Windspeed = application.Windspeed,
                            RainType = application.RainType,
                            MoistureType = application.MoistureType,
                            ApplicationMethod = application.ApplicationMethod,
                            IncorporationMethod = application.IncorporationMethod,
                            IncorporationDelay = application.IncorporationDelay,
                            IsManureTypeLiquid = isLiquid
                        });

                        // Manure analysis (one per application)
                        model.ManureAnalyses.Add(new MannerManureAnalysisViewModel
                        {
                            DryMatterContent = application.DryMatterPercent,
                            TotalNitrogen = application.N,
                            AmmoniumNitrogen = application.NH4N,
                            UricAcidNitrogen = application.UricAcid,
                            NitrateNitrogen = application.NO3N,
                            TotalPhosphate = application.P2O5,
                            TotalPotash = application.K2O,
                            TotalSulphur = application.SO3,
                            TotalMagnesium = application.MgO
                        });

                        // NPK results (one per application)
                        model.MannerNpkResults.Add(new MannerNpkResultViewModel
                        {
                            TotalNitrogen = application.TotalN,
                            CropAvailableNitrogenCurrentCrop = application.CropAvailableNCurrentCrop,
                            NextGrassNitrogenCropCurrentYear = application.NextGrassNitrogenCropCurrentYear,
                            CropAvailableNitrogenFollowingCropYear2 = application.CropAvailableNitrogenFollowingCropYearTwo,
                            NitrogenUseEfficiency = application.NitrogenUseEfficiency,
                            MineralisedNitrogen = application.MineralisedNitrogenLosses,
                            LostNitrateNitrogen = application.LostNitrateLosses,
                            LostAmmoniaNitrogen = application.LostAmmonia,
                            LostDenitrifiedNitrogen = application.LostDenitrified,
                            TotalPhosphate = application.TotalP2O5,
                            CropAvailablePhosphate = application.CropAvailableP2O5,
                            TotalPotash = application.TotalK2O,
                            CropAvailablePotash = application.CropAvailableK2O,
                            TotalSulphur = application.TotalSO3,
                            CropAvailableSulphur = application.CropAvailableSO3,
                            TotalMagnesium = application.TotalMgO,
                            NitrogenValue = application.NitrogenValue,
                            PhosphateValue = application.PhosphateValue,
                            PotashValue = application.PotashValue,
                            TotalValue = application.NitrogenValue + application.PhosphateValue + application.PotashValue
                        });

                        // Conditions/Step32 (one per application)
                        model.MannerEstimationConditions.Add(new MannerEstimationStep32ViewModel
                        {
                            ApplicationMethodId = application.ApplicationMethodID,
                            SoilDrainageEndDate = application.EndOfDrainageDate,
                            RainfallWithinSixHoursId = application.RainfallWithinSixHoursID,
                            RainfallWithinSixHours = application.RainType,
                            WindspeedId = application.WindspeedID,
                            Windspeed = application.Windspeed,
                            MoistureTypeId = application.MoistureID,
                            MoistureType = application.MoistureType,
                            IncorporationMethodId = application.IncorporationMethodID,
                            AutumnCropNitrogenUptake = application.AutumnCropNitrogenUptake,
                            ApplicationDate = application.ApplicationDate,
                            // Fields not on MannerEstimationApplication — pulled from estimation if needed
                            PostCode = mannerFarm?.Postcode,
                            CropTypeId = estimation?.CropTypeID,
                            FieldName = estimation?.FieldName,
                            CropTypeName = estimation?.CropTypeName,
                            TotalRainfall = application.RainfallPostApplication
                        });
                    }
                }
            }

            return View(model);
        }
        private async Task BindWarnings(MannerEstimationDetailsViewModel estimation, MannerEstimationApplicationDetailsViewModel application, MannerEstimationReportViewModel model, int countryId)
        {
            Error? error = null;

            string? closedPeriod = string.Empty;
            var dateWarningViewModel = new MannerEstimationStep13ViewModel();
            (ManureType? manureType, error) = await _mannerLogic.FetchManureTypeByManureTypeId(application.ManureTypeID ?? 0);
            if ((manureType?.HighReadilyAvailableNitrogen == true || countryId == (int)NMP.Commons.Enums.FarmCountry.Scotland) && estimation.MannerEstimation.IsWithinNVZ == true)
            {
                int? cropGroupId = await _mannerEstimationLogic.GetCropGroupByCropTypeId(estimation.MannerEstimation.CropTypeID);
                int? manureGroupId = manureType?.ManureGroupId;
                bool isPerennial = await _cropLogic.FetchIsPerennialByCropTypeId(estimation.MannerEstimation.CropTypeID ?? 0);
                int fieldType = cropGroupId == (int)NMP.Commons.Enums.CropGroup.Grass ? (int)NMP.Commons.Enums.FieldType.Grass : (int)NMP.Commons.Enums.FieldType.Arable;

                bool isSandyShallowSoil = _mannerEstimationLogic.CheckSandyShallowByTopSoilSubSoilId(estimation.MannerEstimation.TopSoilID ?? 0, estimation.MannerEstimation.SubSoilID ?? 0, estimation.MannerFarm?.CountryID ?? 0);
                if (string.IsNullOrEmpty(error?.Message))
                {
                    closedPeriod = Functions.GetMannerClosedPeriod(isSandyShallowSoil, fieldType, estimation.MannerEstimation.SowingDate, estimation.MannerFarm.CountryID ?? 0, cropGroupId, estimation.MannerEstimation.CropTypeID ?? 0, isPerennial);
                }
                int harvestYear = GetHarvestYearFromApplicationDate(application.ApplicationDate);

                // --- date-based warnings ---
                dateWarningViewModel = new MannerEstimationStep13ViewModel
                {
                    ApplicationDate = application.ApplicationDate,
                    FieldName = estimation.MannerEstimation.FieldName ?? string.Empty,
                    ManureTypeName = application.ManureType ?? string.Empty,
                    CountryId = estimation.MannerFarm.CountryID ?? 0,
                    FarmRB209CountryId = estimation.MannerFarm.CountryID ?? 0,
                    CropTypeId = estimation.MannerEstimation.CropTypeID,
                    CropGroupId = cropGroupId,
                    TopSoilId = estimation.MannerEstimation.TopSoilID,
                    SubSoilId = estimation.MannerEstimation.SubSoilID,
                    SowingDate = estimation.MannerEstimation.SowingDate,
                    IsWithinNVZ = estimation.MannerEstimation.IsWithinNVZ,
                    IsFarmOrganic = estimation.MannerFarm.RegisteredOrganicProducer,
                    ManureTypeId = application.ManureTypeID,
                    ClosedPeriod = closedPeriod,
                    MannerEstimationId = estimation.MannerEstimation.ID,
                    MannerEstimationApplicationsId = application.ID,
                    IsWarningMsgNeedToShow = false,
                    IsClosedPeriodWarning = false,
                    IsApplicationJulyToSeptWarning = false,
                    IsEndClosedPeriodFebruaryExistWithinThreeWeeks = false,
                    ManureGroupId = manureGroupId,
                    EncryptedMannerApplicationsId = _mannerEstimationProtector.Protect(application.ID.ToString())
                };

                error = await CheckApplicationDateWarnings(dateWarningViewModel, manureType, harvestYear, persistToSession: false);
            }

            // --- N-field-limit warnings ---
            MannerEstimationNWarningViewModel nWarningViewModel = new MannerEstimationNWarningViewModel
            {
                ManureTypeId = application.ManureTypeID,
                ApplicationRate = application.ApplicationRate,
                ApplicationDate = application.ApplicationDate,
                CountryId = estimation.MannerFarm.CountryID ?? 0,
                MannerEstimationId = estimation.MannerEstimation.ID,
                CropTypeId = estimation.MannerEstimation.CropTypeID,
                UpdatedMannerAppId = application.ID,
                IsWithinNVZ = estimation.MannerEstimation.IsWithinNVZ,
                IsFarmOrganic = estimation.MannerFarm.RegisteredOrganicProducer,
                ClosedPeriod = closedPeriod,
                IsOrgManureNfieldLimitWarning = false,
                IsEndClosedPeriodFebruaryWarning = false,
                IsStartClosedPeriodEndFebWarning = false
            };

            (nWarningViewModel, error) = await NitrogenApplicationLimitWarningMessage(nWarningViewModel, estimation.MannerEstimation.ID, application.ID);

            // --- combine and store against this application ---
            var combinedWarnings = new List<WarningItemViewModel>();
            combinedWarnings.AddRange(BuildApplicationDateWarnings(dateWarningViewModel));
            combinedWarnings.AddRange(BuildNitrogenLimitWarnings(nWarningViewModel));

            model.ApplicationWarnings.Add(new MannerEstimationApplicationWarningViewModel
            {
                ApplicationId = application.ID,
                Warnings = combinedWarnings
            });
        }
        [HttpGet("AddApplicationData")]
        public async Task<IActionResult> AddApplicationData(string? sid)
        {
            MannerEstimationViewModel? mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession();
            mannerEstimationViewModel.MannerEstimationId = Convert.ToInt32(_mannerEstimationProtector.Unprotect(mannerEstimationViewModel.EncryptedMannerEstimationId));
            _mannerEstimationLogic.SetMannerEstimationToSession(mannerEstimationViewModel);
            (MannerEstimationApplication? mannerEstimationApplication, Error? error) = await _mannerEstimationLogic.AddMannerEstimationApplication();
            if (!string.IsNullOrWhiteSpace(error?.Message))
            {
                TempData[_mannerEstimationResultErrorKey] = error.Message;
                return RedirectToAction(_mannerEstimationResultKey, new
                {
                    q = mannerEstimationViewModel.EncryptedMannerEstimationId,
                    sid = sid
                });
            }
            (MannerEstimationResultResponse? mannerEstimationResultResponse, error) = await _mannerEstimationLogic.FetchMannerApplicationResultById(mannerEstimationApplication.MannerEstimationID.Value);
            if (!string.IsNullOrWhiteSpace(error?.Message))
            {
                TempData[_mannerEstimationResultErrorKey] = error.Message;
                return RedirectToAction(_mannerEstimationResultKey, new
                {
                    q = mannerEstimationViewModel.EncryptedMannerEstimationId,
                    sid = sid
                });
            }
            RemoveMannerEstimationSessionByKey(sid);
            return await RedirectToResult(mannerEstimationApplication, mannerEstimationResultResponse, false);
        }

        private async Task<IActionResult> RedirectToResult(MannerEstimationApplication mannerEstimationApplication, MannerEstimationResultResponse? mannerEstimationResultResponse, bool isUpdate)
        {
            string succesMsg = isUpdate ? Resource.lblApplicationDetailUpdated : Resource.lblOrganicMaterialApplicationAdded;

            string tabName = "ApplicationDetails";
            if (mannerEstimationResultResponse?.MannerEstimationApplication != null)
            {
                int applicationNumber = mannerEstimationResultResponse.MannerEstimationApplication
            .FindIndex(x => x.ID == mannerEstimationApplication.ID) + 1;
                if (mannerEstimationResultResponse.MannerEstimationApplication.Count != 3)
                {
                    tabName = string.Format("{0}{1}", "ApplicationDetail", applicationNumber);
                }
                if (mannerEstimationResultResponse.MannerEstimationApplication.Count != 1)
                {
                    succesMsg = isUpdate ? string.Format(Resource.lblMannerApplicationDetailCountUpdated, applicationNumber) : succesMsg;
                    return await RedirectToResultWithSuccessValues(mannerEstimationApplication.MannerEstimationID.Value, succesMsg, tabName);
                }
            }
            return await RedirectToResultWithSuccessValues(mannerEstimationApplication.MannerEstimationID.Value, succesMsg, tabName);
        }

        private List<WarningItemViewModel> BuildApplicationDateWarnings(MannerEstimationStep13ViewModel model)
        {
            var warnings = new List<WarningItemViewModel>();

            if (model.IsClosedPeriodWarning)
            {
                warnings.Add(new WarningItemViewModel
                {
                    Header = model.ClosedPeriodWarningHeader,
                    Para1 = model.ClosedPeriodWarningPara1,
                    Para2 = model.ClosedPeriodWarningPara2,
                    Para3 = model.ClosedPeriodWarningPara3,
                    CodeID = model.ClosedPeriodWarningCodeID,
                    LevelID = model.ClosedPeriodWarningLevelID
                });
            }

            if (model.IsApplicationJulyToSeptWarning)
            {
                warnings.Add(new WarningItemViewModel
                {
                    Header = model.ApplicationJulyToSeptHeader,
                    Para1 = model.ApplicationJulyToSeptPara1,
                    Para2 = model.ApplicationJulyToSeptPara2,
                    Para3 = model.ApplicationJulyToSeptPara3,
                    CodeID = model.ApplicationJulyToSeptCodeID,
                    LevelID = model.ApplicationJulyToSeptLevelID
                });
            }

            if (model.IsEndClosedPeriodFebruaryExistWithinThreeWeeks)
            {
                warnings.Add(new WarningItemViewModel
                {
                    Header = model.EndClosedPeriodFebruaryExistWithinThreeWeeksHeader,
                    Para1 = model.EndClosedPeriodFebruaryExistWithinThreeWeeksPara1,
                    Para2 = model.EndClosedPeriodFebruaryExistWithinThreeWeeksPara2,
                    Para3 = model.EndClosedPeriodFebruaryExistWithinThreeWeeksPara3,
                    CodeID = model.EndClosedPeriodFebruaryExistWithinThreeWeeksCodeID,
                    LevelID = model.EndClosedPeriodFebruaryExistWithinThreeWeeksLevelID
                });
            }

            return warnings;
        }
        private List<WarningItemViewModel> BuildNitrogenLimitWarnings(MannerEstimationNWarningViewModel model)
        {
            var warnings = new List<WarningItemViewModel>();

            if (model.IsOrgManureNfieldLimitWarning)
            {
                warnings.Add(new WarningItemViewModel
                {
                    Header = model.NFieldLimitWarningHeader,
                    Para1 = model.NFieldLimitWarningPara1,
                    Para2 = model.NFieldLimitWarningPara2,
                    Para3 = model.NFieldLimitWarningPara3,
                    CodeID = model.NFieldLimitWarningCodeID,
                    LevelID = model.NFieldLimitWarningLevelID
                });
            }
            if (model.IsEndClosedPeriodFebruaryWarning)
            {
                warnings.Add(new WarningItemViewModel
                {
                    Header = model.EndClosedPeriodEndFebWarningHeader,
                    Para1 = model.EndClosedPeriodEndFebWarningPara1,
                    Para2 = model.EndClosedPeriodEndFebWarningPara2,
                    Para3 = model.EndClosedPeriodEndFebWarningPara3,
                    CodeID = model.EndClosedPeriodEndFebWarningCodeID,
                    LevelID = model.EndClosedPeriodEndFebWarningLevelID
                });
            }
            if (model.IsStartClosedPeriodEndFebWarning)
            {
                warnings.Add(new WarningItemViewModel
                {
                    Header = model.StartClosedPeriodEndFebWarningHeader,
                    Para1 = model.StartClosedPeriodEndFebWarningPara1,
                    Para2 = model.StartClosedPeriodEndFebWarningPara2,
                    Para3 = model.StartClosedPeriodEndFebWarningPara3,
                    CodeID = model.StartClosedPeriodEndFebFebWarningCodeID,
                    LevelID = model.StartClosedPeriodEndFebWarningLevelID
                });
            }

            return warnings;
        }


        [HttpGet("RemoveEstimations/{sid?}")]
        public async Task<IActionResult> RemoveEstimations(string? sid, string? q)
        {
            MannerEstimationStep40ViewModel? model = _mannerEstimationLogic.GetMannerEstimationStep40();
            if (model == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in RemoveEstimations() action");
                return RedirectToDashboard();
            }
            model.EncryptedMannerFarmId = q;
            _mannerEstimationLogic.SetMannerEstimationStep40(model);
            int mannerFarmId = Convert.ToInt32(_mannerEstimationProtector.Unprotect(q));
            await FetchMannerEstimationSelectList(mannerFarmId);
            BindSessionIdInViewBeg(sid);
            return View(model);

        }

        [HttpPost("RemoveEstimations/{sessionId?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveEstimations([FromRoute] string? sessionId, MannerEstimationStep40ViewModel model)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog}  RemoveEstimations() post action called");
            try
            {
                BindSessionIdInViewBeg(sessionId);
                if (model.MannerEstimationIdList == null)
                {
                    ModelState.AddModelError("MannerEstimationIdList", Resource.MsgSelectAtLeastOneNutrientSupplyEstimateToRemove);
                }

                MannerEstimationStep40ViewModel? mannerEstimationStep40ViewModel = _mannerEstimationLogic.GetMannerEstimationStep40();
                if (mannerEstimationStep40ViewModel == null)
                {
                    _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in RemoveEstimations() action");
                    return RedirectToDashboard();
                }
                if (!ModelState.IsValid)
                {
                    int mannerFarmId = Convert.ToInt32(_mannerEstimationProtector.Unprotect(mannerEstimationStep40ViewModel.EncryptedMannerFarmId));
                    await FetchMannerEstimationSelectList(mannerFarmId);
                    return View(mannerEstimationStep40ViewModel);
                }

                model = _mannerEstimationLogic.SetMannerEstimationStep40(model);

                if (model.MannerEstimationIdList.Contains(Resource.lblSelectAll))
                {
                    int mannerFarmId = Convert.ToInt32(_mannerEstimationProtector.Unprotect(mannerEstimationStep40ViewModel.EncryptedMannerFarmId));
                    await FetchMannerEstimationSelectList(mannerFarmId);
                    SelectAllLogic(model, ViewBag.MannerEstimationIdList);
                }
                List<int> mannerEstimationIds = new List<int>();

                foreach (string estimationId in model.MannerEstimationIdList)
                {
                    mannerEstimationIds.Add(Convert.ToInt32(estimationId));
                }
                var result = new
                {
                    mannerEstimationIds
                };

                string jsonString = JsonConvert.SerializeObject(result);
                Error? error = await _mannerEstimationLogic.RemoveMannerEstimations(jsonString);
                if (!string.IsNullOrWhiteSpace(error?.Message))
                {
                    TempData["MannerEstimationRemoveError"] = error.Message;
                    return View(model);
                }
                else
                {
                    RemoveMannerEstimationSessionByKey(sessionId);
                    return RedirectToAction(_mannerHubPageAction, new
                    {
                        q = mannerEstimationStep40ViewModel.EncryptedMannerFarmId,
                        r = _mannerEstimationProtector.Protect(Resource.lblTrue)
                    });
                }
            }
            catch (HttpRequestException hre)
            {
                _logger.LogError(hre, $"{_mannerEstimationControllerForLog}  HttpRequestException in RemoveEstimations() action");
                return Functions.RedirectToErrorHandler((int)(hre.StatusCode ?? HttpStatusCode.InternalServerError));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{_mannerEstimationControllerForLog}  Exception in RemoveEstimations() post action");
                return Functions.RedirectToErrorHandler((int)HttpStatusCode.InternalServerError);
            }
        }

        private async Task FetchMannerEstimationSelectList(int mannerFarmId)
        {
            (List<MannerEstimationSummaryViewModel> mannerEstimations, Error? error) = await _mannerEstimationLogic.FetchMannerEstimateByFarmId(mannerFarmId);
            if (!string.IsNullOrWhiteSpace(error?.Message))
            {
                TempData["Error"] = error.Message;
            }
            if (string.IsNullOrWhiteSpace(error?.Message) && mannerEstimations.Count > 0)
            {
                foreach (var estimation in mannerEstimations)
                {
                    estimation.EncryptedId = _mannerEstimationProtector.Protect(estimation.ID.ToString());
                }
                var selectList = ToSelectList(mannerEstimations, f => f.ID.ToString(), f => string.Format(Resource.lblRemoveEstimationNames, f.Name, f.FarmName, f.ModifiedOn != null ? f.ModifiedOn.Value.ToString(_dateFormat) : f.CreatedOn.Value.ToString(_dateFormat)))
                                .OrderBy(x => x.Text)
                                .ToList();
                ViewBag.MannerEstimationIdList = selectList;
                ViewBag.MannerFarmName = mannerEstimations.FirstOrDefault()?.FarmName;
                int? farmId = mannerEstimations.FirstOrDefault()?.ID;
                ViewBag.MannerFarmId = _mannerEstimationProtector.Protect(farmId.ToString());
            }
        }
        private static void SelectAllLogic(MannerEstimationStep40ViewModel model, List<SelectListItem> fieldSelectList)
        {
            if (model.MannerEstimationIdList.Contains(Resource.lblSelectAll))
                model.MannerEstimationIdList = fieldSelectList
                    .Where(x => x.Value != Resource.lblSelectAll)
                    .Select(x => x.Value)
                    .ToList();
        }




        private static List<SelectListItem> ToSelectList<T>(IEnumerable<T> source, Func<T, string> value, Func<T, string> text)
        {
            return source
                .Select(x => new SelectListItem
                {
                    Value = value(x),
                    Text = text(x)
                })
                .ToList();
        }
        [HttpGet("RemoveMannerEstimateApplication/{sid?}")]
        public async Task<IActionResult?> RemoveMannerEstimateApplication(string? sid, string? q)
        {
            MannerEstimationStep41ViewModel? model = _mannerEstimationLogic.GetMannerEstimationStep41();
            if (model == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in RemoveMannerEstimateApplication() action");
                return RedirectToDashboard();
            }
            BindSessionIdInViewBeg(sid);
            if (!string.IsNullOrWhiteSpace(q))
            {
                int mannerEstimateId = Convert.ToInt32(_mannerEstimationProtector.Unprotect(q));
                model.EncryptedMannerEstimateId = q;
                _mannerEstimationLogic.SetMannerEstimationStep41(model);
                (MannerEstimationResultResponse? mannerEstimationResult, Error? error) = await _mannerEstimationLogic.FetchMannerApplicationResultById(mannerEstimateId);
                if (!string.IsNullOrWhiteSpace(error?.Message))
                {
                    TempData[_mannerEstimationResultErrorKey] = error.Message;
                    return RedirectToAction(_mannerEstimationResultKey, new
                    {
                        q = q,
                        sid = sid

                    });
                }
                ViewBag.MannerFarmName = mannerEstimationResult.MannerFarm.Name;
                ViewBag.MannerFarmId = _mannerEstimationProtector.Protect(mannerEstimationResult.MannerFarm.ID.ToString());
                ViewBag.ApplicationList = BindApplicationList(mannerEstimationResult);
            }
            return View(model);
        }
        [HttpPost("RemoveMannerEstimateApplication/{sessionId?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveMannerEstimateApplication([FromRoute] string? sessionId, MannerEstimationStep41ViewModel model)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog}  UpdatePotashPrice() post action called");
            MannerEstimationStep41ViewModel? mannerEstimationStep41ViewModel = _mannerEstimationLogic.GetMannerEstimationStep41();
            if (mannerEstimationStep41ViewModel == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in RemoveMannerEstimateApplication() action");
                return RedirectToDashboard();
            }
            Error? error = null;

            BindSessionIdInViewBeg(sessionId);
            if (model.MannerEstimateApplicationId == null)
            {
                ModelState.AddModelError("MannerEstimateApplicationId", Resource.MsgSelectAnOptionBeforeContinuing);
            }
            if (!ModelState.IsValid)
            {
                int mannerEstimateId = Convert.ToInt32(_mannerEstimationProtector.Unprotect(mannerEstimationStep41ViewModel.EncryptedMannerEstimateId));
                (MannerEstimationResultResponse? mannerEstimationResult, error) = await _mannerEstimationLogic.FetchMannerApplicationResultById(mannerEstimateId);
                if (!string.IsNullOrWhiteSpace(error?.Message))
                {
                    TempData[_mannerEstimationResultErrorKey] = error.Message;
                    return RedirectToAction(_mannerEstimationResultKey, new
                    {
                        q = mannerEstimationStep41ViewModel.EncryptedMannerEstimateId,
                        sid = sessionId

                    });
                }
                ViewBag.ApplicationList = BindApplicationList(mannerEstimationResult);
                ViewBag.MannerFarmName = mannerEstimationResult.MannerFarm.Name;
                ViewBag.MannerFarmId = _mannerEstimationProtector.Protect(mannerEstimationResult.MannerFarm.ID.ToString());
                return View(mannerEstimationStep41ViewModel);
            }

            int mannerApplicationId = Convert.ToInt32(_mannerEstimationProtector.Unprotect(mannerEstimationStep41ViewModel.EncryptedMannerEstimateId));
            (_, error) = await _mannerEstimationLogic.DeleteMannerEstimateApplicationById(model.MannerEstimateApplicationId.Value);
            if (!string.IsNullOrWhiteSpace(error?.Message))
            {
                TempData["RemoveMannerEstimateApplicationError"] = error.Message;
                return View(model);
            }

            RemoveMannerEstimationSessionByKey(sessionId);
            string successMsg = Resource.lblOrganicMaterialApplicationRemoved;

            return await RedirectToResultWithSuccessValues(mannerApplicationId, successMsg, "Nutrients");

        }

        private static List<SelectListItem> BindApplicationList(MannerEstimationResultResponse mannerEstimationResult)
        {
            List<MannerEstimationApplicationDetailsViewModel>? mannerEstimationApplication = mannerEstimationResult.MannerEstimationApplication.ToList();
            List<SelectListItem> selectListItem = mannerEstimationApplication
     .Select((x, index) => new SelectListItem
     {
         Value = x.ID.ToString(),
         Text = $"Application {index + 1}",
         Group = new SelectListGroup
         {
             Name = $"{x.ManureType}, {(x.ApplicationDate.ToLocalTime()):dd MMM yyyy}"
         }
     })
     .ToList();
            return selectListItem;

        }
        [HttpGet("MannerFarmList")]
        public async Task<IActionResult> MannerFarmList(string? q, string? r)
        {
            ViewBag.IsNewFarm = _mannerEstimationProtector.Protect(Resource.lblFalse);
            Guid organisationId = GetOrganisationId();
            (List<MannerFarmViewModel> mannerFarmList, _) = await _mannerEstimationLogic.FetchMannerFarmListByOrgId(organisationId);
            if (mannerFarmList.Count > 0)
            {
                foreach (var mannerfarm in mannerFarmList)
                {
                    mannerfarm.EncryptedId = _mannerEstimationProtector.Protect(mannerfarm.ID.ToString());
                }
            }

            ViewBag.NameAction = _mannerEstimationProtector.Protect(_nameKey);
            ViewBag.MannerHubPageAction = _mannerEstimationProtector.Protect(_mannerHubPageAction);
            ViewBag.RemoveMannerFarmAction = _mannerEstimationProtector.Protect(_removeMannerFarmKey);
            ViewBag.MannerFarmList = mannerFarmList.OrderBy(x => x.Name).ToList();

            if (!string.IsNullOrWhiteSpace(q))
            {
                ViewBag.Success = Resource.lblTrue;
            }
            else if (mannerFarmList.Count == 0)
            {
                if (!string.IsNullOrWhiteSpace(r))
                {
                    return RedirectToAction("Index", "DashBoard", new { area = "" });
                }
                string isNewFarm = ViewBag.IsNewFarm;
                return RedirectFromMannerFarmList(_mannerEstimationProtector.Protect(_nameKey), null, isNewFarm);
            }
            return View();
        }
        [HttpGet("AddNewMannerEstimate")]
        public async Task<IActionResult> AddNewMannerEstimate(string? sid)
        {
            (MannerEstimationApplication? mannerEstimationApplicationResult, Error? error)
                    = await _mannerEstimationLogic.AddNewMannerEstimation();

            if (!string.IsNullOrWhiteSpace(error?.Message))
            {
                TempData[_conditionsAffectingNutrientsErrorKey] = error.Message;
                return RedirectToAction(_conditionsAffectingNutrients, new { sid = sid });
            }
            if (!string.IsNullOrWhiteSpace(sid))
            {
                RemoveMannerEstimationSessionByKey(sid);
            }
            if (mannerEstimationApplicationResult != null && mannerEstimationApplicationResult.MannerEstimationID != null)
            {
                (string sessionId, _) = await BindDataWithNewSessionId(mannerEstimationApplicationResult.MannerEstimationID.Value);
                return RedirectToAction(_mannerEstimationResultKey, new
                {
                    q = _mannerEstimationProtector.Protect(
                      mannerEstimationApplicationResult.MannerEstimationID.ToString()),
                    r = _mannerEstimationProtector.Protect(Resource.lblTrue),
                    sid = sessionId
                });
            }
            return RedirectToAction(_conditionsAffectingNutrients, new { sid = sid });
        }
        [HttpGet("RemoveMannerFarm/{sid?}")]
        public async Task<IActionResult> RemoveMannerFarm(string? sid, string? q)
        {
            MannerEstimationStep42ViewModel? model = _mannerEstimationLogic.GetMannerEstimationStep42();
            if (model == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in RemoveMannerFarm() action");
                return RedirectToDashboard();
            }
            await FetchRemoveMannerFarmSelectList();
            BindSessionIdInViewBeg(sid);
            return View(model);

        }

        [HttpPost("RemoveMannerFarm/{sessionId?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveMannerFarm([FromRoute] string? sessionId, MannerEstimationStep42ViewModel model)
        {
            _logger.LogTrace($"{_mannerEstimationControllerForLog}  RemoveEstimations() post action called");
            try
            {
                BindSessionIdInViewBeg(sessionId);
                if (model.MannerFarmIdList == null)
                {
                    ModelState.AddModelError("MannerFarmIdList", Resource.MsgSelectAtLeastOneNutrientSupplyEstimateToRemove);
                }

                MannerEstimationStep42ViewModel? mannerEstimationStep42ViewModel = _mannerEstimationLogic.GetMannerEstimationStep42();
                if (mannerEstimationStep42ViewModel == null)
                {
                    _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in RemoveMannerFarm() action");
                    return RedirectToDashboard();
                }
                if (!ModelState.IsValid)
                {
                    await FetchRemoveMannerFarmSelectList();
                    return View(mannerEstimationStep42ViewModel);
                }

                if (model.MannerFarmIdList.Contains(Resource.lblSelectAll))
                {
                    List<SelectListItem> mannerFarmList = await FetchRemoveMannerFarmSelectList();
                    if (model.MannerFarmIdList.Contains(Resource.lblSelectAll) && mannerFarmList != null)
                    {
                        model.MannerFarmIdList = mannerFarmList
                            .Where(x => x.Value != Resource.lblSelectAll)
                            .Select(x => x.Value)
                            .ToList();
                    }
                }
                List<int> mannerFarmsIds = new List<int>();

                foreach (string farmId in model.MannerFarmIdList)
                {
                    mannerFarmsIds.Add(Convert.ToInt32(farmId));
                }
                var result = new
                {
                    mannerFarmsIds
                };

                string jsonString = JsonConvert.SerializeObject(result);
                Error? error = await _mannerEstimationLogic.RemoveMannerFarms(jsonString);
                if (!string.IsNullOrWhiteSpace(error?.Message))
                {
                    TempData["MannerFarmRemoveError"] = error.Message;
                    return View(model);
                }
                else
                {
                    RemoveMannerEstimationSessionByKey(sessionId);
                    return RedirectToAction("MannerFarmList", new
                    {
                        q = _mannerEstimationProtector.Protect(Resource.lblTrue)
                    });
                }
            }
            catch (HttpRequestException hre)
            {
                _logger.LogError(hre, $"{_mannerEstimationControllerForLog}  HttpRequestException in RemoveEstimations() action");
                return Functions.RedirectToErrorHandler((int)(hre.StatusCode ?? HttpStatusCode.InternalServerError));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{_mannerEstimationControllerForLog}  Exception in RemoveEstimations() post action");
                return Functions.RedirectToErrorHandler((int)HttpStatusCode.InternalServerError);
            }


        }
        [HttpGet("RemoveMannerEstimationSessionByKey")]
        public void RemoveMannerEstimationSessionByKey(string? sessionId)
        {
            if (!string.IsNullOrWhiteSpace(sessionId))
            {
                _mannerEstimationLogic.RemoveMannerEstimationSession(sessionId);
            }
        }
        private async Task<List<SelectListItem>> FetchRemoveMannerFarmSelectList()
        {
            List<SelectListItem> selectListItems = new List<SelectListItem>();
            Guid organisationId = GetOrganisationId();
            (List<MannerFarmViewModel> mannerFarmList, _) = await _mannerEstimationLogic.FetchMannerFarmListByOrgId(organisationId);
            if (mannerFarmList.Count > 0)
            {
                foreach (var mannerfarm in mannerFarmList)
                {
                    mannerfarm.EncryptedId = _mannerEstimationProtector.Protect(mannerfarm.ID.ToString());
                }
                var selectList = ToSelectList(mannerFarmList, f => f.ID.ToString(), f => string.Format(Resource.lblRemoveMannerFarm, f.Name, f.LastUpdatedDate != null ? f.LastUpdatedDate.Value.ToString(_dateFormat) : f.CreatedOn.Value.ToString(_dateFormat)))
                            .OrderBy(x => x.Text)
                            .ToList();
                selectListItems = selectList;
                ViewBag.MannerFarmIdList = selectList;
            }
            return selectListItems;



        }


        [HttpPost("UpdateNutrientValues/{sessionId?}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateNutrientValues([FromRoute] string? sessionId, MannerEstimationStep25ViewModel model)
        {
            MannerEstimationStep25ViewModel? mannerEstimationStep25ViewModel = await _mannerEstimationLogic.GetMannerEstimationStep25(false);
            if (mannerEstimationStep25ViewModel == null)
            {
                _logger.LogError($"{_mannerEstimationControllerForLog} Session not found in UpdateNutrientValues() action");
                return RedirectToDashboard();
            }
            model.ManureTypeId = mannerEstimationStep25ViewModel.ManureTypeId;
            CheckNutrientValuesIfNull(model);
            BindSessionIdInViewBeg(sessionId);
            ValidateNutrientValues(model);
            if (!ModelState.IsValid)
            {
                model = await _mannerEstimationLogic.GetMannerEstimationStep25(false);
                return View(_manualNutrientValuesKey, model);
            }

            var manureNutrientResponse = new ManureNutrientResponse
            {
                id = mannerEstimationStep25ViewModel.ManureTypeId.Value,
                dryMatter = model.DryMatterPercent.Value,
                totalN = model.N.Value,
                uric = model.UricAcid.Value,
                p2O5 = model.P2O5.Value,
                k2O = model.K2O.Value,
                sO3 = model.SO3.Value,
                mgO = model.MgO.Value
            };

            var (manureNutrientResult, _) =
                await _mannerLogic.CalculateDefaultNutrientValueBasedOnDryMatter(
                    manureNutrientResponse);

            if (manureNutrientResult != null)
            {
                mannerEstimationStep25ViewModel.N = Math.Round(manureNutrientResult.totalN, 2);
                mannerEstimationStep25ViewModel.NO3N = Math.Round(manureNutrientResult.nO3N, 2);
                mannerEstimationStep25ViewModel.NH4N = Math.Round(manureNutrientResult.nH4N, 2);
                mannerEstimationStep25ViewModel.UricAcid = Math.Round(manureNutrientResult.uric, 2);
                mannerEstimationStep25ViewModel.P2O5 = Math.Round(manureNutrientResult.p2O5, 2);
                mannerEstimationStep25ViewModel.K2O = Math.Round(manureNutrientResult.k2O, 2);
                mannerEstimationStep25ViewModel.SO3 = Math.Round(manureNutrientResult.sO3, 2);
                mannerEstimationStep25ViewModel.MgO = Math.Round(manureNutrientResult.mgO, 2);
                mannerEstimationStep25ViewModel.DryMatterPercent = manureNutrientResult.dryMatter;
                mannerEstimationStep25ViewModel.IsCalculateBasedOnDryMatter = true;

            }
            ModelState.Clear();
            mannerEstimationStep25ViewModel = await _mannerEstimationLogic
                .SetMannerEstimationStep25(mannerEstimationStep25ViewModel, true);
            return View(_manualNutrientValuesKey, mannerEstimationStep25ViewModel);
        }
        [HttpGet("BindSoilOrCropTypeChangeData/{sid?}")]
        public async Task<IActionResult> BindSoilOrCropTypeChangeData(string? sid, string? actionName, string? q)
        {
            var model = _mannerEstimationLogic.GetMannerEstimationFromSession(sid)
            ?? new MannerEstimationViewModel();

            await BindFarmFieldOrCropDataUpdate(q, sid);

            model = _mannerEstimationLogic.GetMannerEstimationFromSession(sid)
                    ?? model;


            int mannerEstimationId = Convert.ToInt32(_mannerEstimationProtector.Unprotect(q));
            (List<MannerEstimationApplication>? mannerEstimationApplications, Error? error) = await _mannerEstimationLogic.FetchMannerApplicationsByMannerEstimationId(mannerEstimationId);
            if (!string.IsNullOrWhiteSpace(error?.Message) || mannerEstimationApplications == null)
            {
                TempData["MannerEstimationResultError"] = error?.Message;
                return RedirectToAction(_mannerEstimationResultKey, new
                {
                    q = q,
                    sid = sid
                });
            }

            model.SoilTypeOrCropTypeChangeMannerEstimationApplication =
             JsonConvert.DeserializeObject<List<MannerEstimationApplicationDetailsViewModel>>(
                 JsonConvert.SerializeObject(mannerEstimationApplications));
            int counter = 1;
            for (int i = 0; i < model.SoilTypeOrCropTypeChangeMannerEstimationApplication.Count; i++)
            {
                model.SoilTypeOrCropTypeChangeMannerEstimationApplication[i].ApplicationNo = counter;
                model.SoilTypeOrCropTypeChangeMannerEstimationApplication[i].EncryptedApplicationId = _mannerEstimationProtector.Protect(model.SoilTypeOrCropTypeChangeMannerEstimationApplication[i].ID.ToString());

                counter++;
            }
            model.SoilOrCropTypeChangeCounter = 1;

            string actionForRedirect = _mannerEstimationProtector.Unprotect(actionName);
            model.EncryptedSoilOrCropTypeChangeCounter = _mannerEstimationProtector.Protect(model.SoilOrCropTypeChangeCounter.ToString());
            model.IsTopSoilChange = actionForRedirect == _topSoilKey;
            model.IsCropTypeChange = actionForRedirect == _cropGroupKey || actionForRedirect == _cropTypeKey;
            _mannerEstimationLogic.SetMannerEstimationToSession(model);

            await BindDataInModelIfSoilOrCropTypeChange(model);
            if (actionForRedirect.Equals(_sowingDate))
            {
                model.IsComingForSowingDateChange = true;
            }
            _mannerEstimationLogic.SetMannerEstimationToSession(model);

            return RedirectToAction(actionForRedirect, _mannerEstimationKey, new { sid = sid });

        }

        private async Task BindDataInModelIfSoilOrCropTypeChange(MannerEstimationViewModel mannerEstimationViewModel, bool isDefault = true)
        {
            if (mannerEstimationViewModel.SoilTypeOrCropTypeChangeMannerEstimationApplication != null)
            {
                var application = mannerEstimationViewModel.SoilTypeOrCropTypeChangeMannerEstimationApplication.FirstOrDefault(x => x.ApplicationNo == mannerEstimationViewModel.SoilOrCropTypeChangeCounter);

                if (application != null)
                {
                    mannerEstimationViewModel = await BindMannerEstimationApplicationDataForSoilOrCropTypeChange(mannerEstimationViewModel);
                    if (isDefault)
                    {
                        mannerEstimationViewModel.MannerEstimationStep32.AutumnCropNitrogenUptake = (mannerEstimationViewModel.IsCropGroupChange || mannerEstimationViewModel.IsCropTypeChange) ? null : mannerEstimationViewModel.MannerEstimationStep32.AutumnCropNitrogenUptake;
                    }
                    mannerEstimationViewModel.MannerEstimationStep32.IsTotalRainfallEnteredManual = await BindIsTotalRainfallEnteredManualForCropTypeChange(mannerEstimationViewModel);
                    var (manureType, _) = await _mannerLogic.FetchManureTypeByManureTypeId(mannerEstimationViewModel.MannerEstimationStep12.ManureTypeId.Value);

                    if (manureType != null)
                    {
                        _mannerEstimationLogic.BindApplicationRateMethodIfSoilOrCropTypeChange(mannerEstimationViewModel, manureType);
                    }
                }
            }
        }

        private async Task<bool> BindIsTotalRainfallEnteredManualForCropTypeChange(MannerEstimationViewModel mannerEstimationViewModel)
        {
            DateTime? applicationDate = mannerEstimationViewModel.MannerEstimationStep13.ApplicationDate;
            DateTime? soilDrainageEndDate = mannerEstimationViewModel.MannerEstimationStep32.SoilDrainageEndDate;
            if (applicationDate == null || soilDrainageEndDate == null)
            {
                return false;
            }
            var rainfallPostCodeApplication = new
            {
                applicationDate = applicationDate.Value.ToString(_dateStringLiteral),
                endOfSoilDrainageDate = soilDrainageEndDate.Value.ToString(_dateStringLiteral),
                climateDataPostcode = mannerEstimationViewModel.MannerEstimationStep3.Postcode[..4].Trim()
            };

            int totalRainfallDefault = await _organicManureLogic
                 .FetchRainfallByPostcodeAndDateRange(
                     JsonConvert.SerializeObject(rainfallPostCodeApplication));
            return totalRainfallDefault != mannerEstimationViewModel.MannerEstimationStep32.TotalRainfall;
        }

        private async Task<MannerEstimationViewModel> BindMannerEstimationApplicationDataForSoilOrCropTypeChange(MannerEstimationViewModel mannerEstimationViewModel)
        {
            MannerEstimationApplicationDetailsViewModel mannerEstimationApplicationDetailsViewModel = mannerEstimationViewModel.SoilTypeOrCropTypeChangeMannerEstimationApplication.FirstOrDefault(x => x.ApplicationNo == mannerEstimationViewModel.SoilOrCropTypeChangeCounter);
            if (mannerEstimationApplicationDetailsViewModel != null)
            {
                MannerEstimationApplication mannerEstimationApplication =
              JsonConvert.DeserializeObject<MannerEstimationApplication>(
                  JsonConvert.SerializeObject(mannerEstimationApplicationDetailsViewModel));

                mannerEstimationViewModel = await _mannerEstimationLogic.MapApplicationDetailToViewModel(mannerEstimationViewModel, mannerEstimationApplication);
                await _mannerEstimationLogic.BindConditionAffectingNutrientValues(mannerEstimationViewModel);
            }
            return mannerEstimationViewModel;
        }
        [HttpGet("BackRedirectActionForApplicationDate")]
        public async Task<IActionResult> BackRedirectActionForApplicationDate(string? sid)
        {
            MannerEstimationViewModel? mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession(sid);
            if (!string.IsNullOrWhiteSpace(mannerEstimationViewModel?.EncryptedSoilOrCropTypeChangeCounter))
            {
                if (mannerEstimationViewModel.SoilOrCropTypeChangeCounter != 1)
                {
                    mannerEstimationViewModel.SoilOrCropTypeChangeCounter--;
                    await BindDataInModelIfSoilOrCropTypeChange(mannerEstimationViewModel, false);
                    _mannerEstimationLogic.SetMannerEstimationToSession(mannerEstimationViewModel);
                }
                mannerEstimationViewModel.EncryptedSoilOrCropTypeChangeCounter = _mannerEstimationProtector.Protect(mannerEstimationViewModel.SoilOrCropTypeChangeCounter.ToString());
                _mannerEstimationLogic.SetMannerEstimationToSession(mannerEstimationViewModel);
                return RedirectToAction(_conditionsAffectingNutrients, new { sid = sid });
            }
            if (!string.IsNullOrWhiteSpace(mannerEstimationViewModel?.MannerEstimationStep13.EncryptedMannerEstimateId) && !mannerEstimationViewModel.MannerEstimationStep13.IsManureTypeChange && !mannerEstimationViewModel.MannerEstimationStep13.IsComingForAddNewApplication)
            {
                return RedirectToAction("MannerEstimationResult", new { sid = sid, q = mannerEstimationViewModel.MannerEstimationStep13.EncryptedMannerEstimateId });
            }
            return RedirectToAction("ManureType", new { sid = sid });
        }

        private MannerEstimationViewModel ResetViewModelProperty(string? sid)
        {
            MannerEstimationViewModel? model = _mannerEstimationLogic.GetMannerEstimationFromSession(sid);
            if (model != null)
            {
                model.EncryptedSoilOrCropTypeChangeCounter = null;
                model.SoilOrCropTypeChangeCounter = null;
                model.IsTopSoilChange = false;
                model.SoilTypeOrCropTypeChangeMannerEstimationApplication = null;
                model.IsCropTypeChange = false;
                model.OldCropTypeId = null;
                model.IsComingForAddNewApplication = false;
                model.MannerEstimationStep1 = new MannerEstimationStep1ViewModel();
                model.MannerEstimationStep2 = new MannerEstimationStep2ViewModel();
                model.MannerEstimationStep3 = new MannerEstimationStep3ViewModel();
                model.MannerEstimationStep4 = new MannerEstimationStep4ViewModel();
                model.MannerEstimationStep5 = new MannerEstimationStep5ViewModel();
                model.MannerEstimationStep6 = new MannerEstimationStep6ViewModel();
                model.MannerEstimationStep7 = new MannerEstimationStep7ViewModel();
                model.MannerEstimationStep8 = new MannerEstimationStep8ViewModel();
                model.MannerEstimationStep9 = new MannerEstimationStep9ViewModel();
                model.MannerEstimationStep10 = new MannerEstimationStep10ViewModel();
                model.MannerEstimationStep11 = new MannerEstimationStep11ViewModel();
                model.MannerEstimationStep12 = new MannerEstimationStep12ViewModel();
                model.MannerEstimationStep13 = new MannerEstimationStep13ViewModel();
                model.MannerEstimationStep14 = new MannerEstimationStep14ViewModel();
                model.MannerEstimationStep15 = new MannerEstimationStep15ViewModel();
                model.MannerEstimationStep16 = new MannerEstimationStep16ViewModel();
                model.MannerEstimationStep17 = new MannerEstimationStep17ViewModel();
                model.MannerEstimationStep18 = new MannerEstimationStep18ViewModel();
                model.MannerEstimationStep19 = new MannerEstimationStep19ViewModel();
                model.MannerEstimationStep20 = new MannerEstimationStep20ViewModel();
                model.MannerEstimationStep21 = new MannerEstimationStep21ViewModel();
                model.MannerEstimationStep22 = new MannerEstimationStep22ViewModel();
                model.MannerEstimationStep23 = new MannerEstimationStep23ViewModel();
                model.MannerEstimationStep24 = new MannerEstimationStep24ViewModel();
                model.MannerEstimationStep25 = new MannerEstimationStep25ViewModel();
                model.MannerEstimationStep26 = new MannerEstimationStep26ViewModel();
                model.MannerEstimationStep27 = new MannerEstimationStep27ViewModel();
                model.MannerEstimationStep28 = new MannerEstimationStep28ViewModel();
                model.MannerEstimationStep29 = new MannerEstimationStep29ViewModel();
                model.MannerEstimationStep30 = new MannerEstimationStep30ViewModel();
                model.MannerEstimationStep31 = new MannerEstimationStep31ViewModel();
                model.MannerEstimationStep32 = new MannerEstimationStep32ViewModel();


            }
            return model;
        }
        [HttpGet("RedirectFromMannerFarmList")]
        public IActionResult RedirectFromMannerFarmList(string r, string? q, string? isNewFarm)
        {
            string action = string.Empty;
            if (!string.IsNullOrWhiteSpace(r))
            {
                action = _mannerEstimationProtector.Unprotect(r);
            }
            string sessionId = _mannerEstimationLogic.SetMannerEstimationToSession(new MannerEstimationViewModel());
            if (action == _nameKey)
            {
                return RedirectToAction(_nameKey, new { s = isNewFarm, sid = sessionId });
            }
            else if (action == _removeMannerFarmKey)
            {
                return RedirectToAction(_removeMannerFarmKey, new { sid = sessionId });
            }
            else if (action == _mannerHubPageAction)
            {
                return RedirectToAction(_mannerHubPageAction, new { q = q });
            }
            return RedirectToAction(_mannerFarmListKey);
        }
        [HttpGet("RedirectFromMannerHubPage")]
        public async Task<IActionResult> RedirectFromMannerHubPage(string r, string? q, string s, string? t)//r=actioName,q = encryptedMannerFarmId,s=encryptedEstimateId,t=successMsg
        {
            string action = string.Empty;
            if (!string.IsNullOrWhiteSpace(r))
            {
                action = _mannerEstimationProtector.Unprotect(r);
            }
            string sessionId = _mannerEstimationLogic.SetMannerEstimationToSession(new MannerEstimationViewModel());
            MannerEstimationViewModel? mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession(sessionId);
            mannerEstimationViewModel = mannerEstimationViewModel ?? new MannerEstimationViewModel();

            if (!string.IsNullOrWhiteSpace(q))
            {
                int mannerFarmId = Convert.ToInt32(_mannerEstimationProtector.Unprotect(q));
                mannerEstimationViewModel.MannerFarmId = mannerFarmId;
                mannerEstimationViewModel.EncryptedMannerFarmId = q;
                _mannerEstimationLogic.SetMannerEstimationToSession(mannerEstimationViewModel);
                await _mannerEstimationLogic.BindFarmDataForMannerEstimateUpdateOrCreate(mannerFarmId, sessionId);
                mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession(sessionId);
            }

            _mannerEstimationLogic.SetMannerEstimationToSession(mannerEstimationViewModel);
            if (action == _nameKey)
            {
                mannerEstimationViewModel.IsNewEstimate = true;
                _mannerEstimationLogic.SetMannerEstimationToSession(mannerEstimationViewModel);
                return RedirectToAction(_nameKey, new { sid = sessionId });
            }
            else if (action == _removeEstimationsKey)
            {
                return RedirectToAction(_removeEstimationsKey, new { sid = sessionId, q = q });
            }
            else if (action == _mannerEstimationResultKey)
            {
                return RedirectToAction(_mannerEstimationResultKey, new { q = s, r = t, sid = sessionId });
            }
            return RedirectToAction(_mannerFarmListKey);
        }
        [HttpGet("RedirectFromMannerEstimateResult")]
        public async Task<IActionResult> RedirectFromMannerEstimateResult(string q, string r, string s, string? t)//q=actioName,r = encryptedMannerFarmId,s=encryptedEstimateId
        {
            string action = string.Empty;
            if (!string.IsNullOrWhiteSpace(q))
            {
                action = _mannerEstimationProtector.Unprotect(q);
            }
            string sessionId = _mannerEstimationLogic.SetMannerEstimationToSession(new MannerEstimationViewModel());
            MannerEstimationViewModel? mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession(sessionId);
            mannerEstimationViewModel = mannerEstimationViewModel ?? new MannerEstimationViewModel();
            if (mannerEstimationViewModel.MannerEstimationStep31 != null)
            {
                mannerEstimationViewModel.MannerEstimationStep31.Name = string.Empty;
                mannerEstimationViewModel.MannerEstimationStep31.IsCopyEstimate = null;
            }
            ViewBag.SessionId = sessionId;
            mannerEstimationViewModel.IsNewEstimate = false;
            mannerEstimationViewModel.IsCopyEstimate = null;
            if (!string.IsNullOrWhiteSpace(r))
            {
                int mannerFarmId = Convert.ToInt32(_mannerEstimationProtector.Unprotect(r));
                mannerEstimationViewModel.MannerFarmId = mannerFarmId;
                mannerEstimationViewModel.EncryptedMannerFarmId = r;
                _mannerEstimationLogic.SetMannerEstimationToSession(mannerEstimationViewModel);
                await _mannerEstimationLogic.BindFarmDataForMannerEstimateUpdateOrCreate(mannerFarmId, sessionId);
                mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession(sessionId);
            }
            if (!string.IsNullOrWhiteSpace(s) && action != _nameKey)
            {
                mannerEstimationViewModel.EncryptedMannerEstimationId = s;
                _mannerEstimationLogic.SetMannerEstimationToSession(mannerEstimationViewModel);
                int mannerEstimateId = Convert.ToInt32(_mannerEstimationProtector.Unprotect(s));
                await _mannerEstimationLogic.BindMannerEstimationDataForUpdate(mannerEstimateId, sessionId);
                mannerEstimationViewModel = _mannerEstimationLogic.GetMannerEstimationFromSession(sessionId);
            }
            _mannerEstimationLogic.SetMannerEstimationToSession(mannerEstimationViewModel);
            if (action == _nameKey)
            {
                return RedirectToAction(_nameKey, new { sid = sessionId, r = s });
            }
            else if (action == _manureGroupKey)
            {
                return RedirectToAction(_manureGroupKey, new { r = s, s = t, sid = sessionId });
            }
            else if (action == "RemoveMannerEstimateApplication")
            {
                return RedirectToAction("RemoveMannerEstimateApplication", new { q = s, sid = sessionId });
            }
            return RedirectToAction(_mannerHubPageAction, new { q = r });
        }

    }
}