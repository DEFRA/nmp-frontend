using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using NMP.Commons.Enums;
using NMP.Commons.Helpers;
using NMP.Commons.Models;
using NMP.Commons.Resources;
using NMP.Commons.ServiceResponses;
using NMP.Commons.ViewModels;
using NMP.Core.Attributes;
using NMP.Core.Interfaces;
using System.Text;
using System.Web;
using static System.Runtime.InteropServices.JavaScript.JSType;
using Error = NMP.Commons.ServiceResponses.Error;
namespace NMP.Services;

[Service(ServiceLifetime.Scoped)]
public class CropService(ILogger<CropService> logger, IHttpContextAccessor httpContextAccessor, IHttpClientFactory clientFactory, TokenRefreshService tokenRefreshService, IRedisCacheService redisCacheService, IMemoryCacheService memoryCacheService, ICropTypeLinkingService cropTypeLinkingService) : CacheableService(httpContextAccessor, clientFactory, tokenRefreshService, redisCacheService, memoryCacheService), ICropService
{
    private readonly ILogger<CropService> _logger = logger;
    private readonly ICropTypeLinkingService _cropTypeLinkingService = cropTypeLinkingService;
    private const string _applicationJson = "application/json";
    private const string _string = "string";
    public async Task<(bool, Error?)> AddCropNutrientManagementPlanAsync(CropDataWrapper cropData)
    {
        string jsonData = JsonConvert.SerializeObject(cropData);
        bool success = false;
        Error? error = null;
        try
        {
            HttpClient httpClient = await GetNMPAPIClient();
            var response = await httpClient.PostAsync(ApiurlHelper.AddCropNutrientManagementPlanAPI, new StringContent(jsonData, Encoding.UTF8, _applicationJson));
            
            string result = await response.Content.ReadAsStringAsync();
            ResponseWrapper? responseWrapper = JsonConvert.DeserializeObject<ResponseWrapper>(result);
            if (response.IsSuccessStatusCode && responseWrapper != null && responseWrapper.Data != null && responseWrapper?.Data?.GetType().Name.ToLower() != _string)
            {
                var cropResponsss = responseWrapper?.Data?.Recommendations;
                if (cropResponsss != null)
                {
                    success = true;
                }
            }
            else
            {
                error = _logger.ExtractError(responseWrapper, error);
            }
        }
        catch (HttpRequestException hre)
        {
            error = _logger.HandleHttpRequestException(hre, error);
        }
        catch (Exception ex)
        {
            error = _logger.HandleException(ex, error);
        }
        return (success, error);
    }

    public async Task<List<PlanSummaryResponse>> FetchPlanSummaryByFarmIdAsync(int farmId, int type)
    {
        List<PlanSummaryResponse> planSummaryList = [];
        Error? error = null;
        try
        {
            HttpClient httpClient = await GetNMPAPIClient();
            var response = await httpClient.GetAsync(string.Format(ApiurlHelper.FetchPlanSummaryByFarmIdAPI, HttpUtility.UrlEncode(farmId.ToString()), HttpUtility.UrlEncode(type.ToString())));
            string result = await response.Content.ReadAsStringAsync();
            ResponseWrapper? responseWrapper = JsonConvert.DeserializeObject<ResponseWrapper>(result);
            if (response.IsSuccessStatusCode)
            {
                if (responseWrapper != null && responseWrapper.Data != null)
                {
                    var planSummaryResponses = responseWrapper?.Data?.ToObject<List<PlanSummaryResponse>>();
                    planSummaryList.AddRange(planSummaryResponses);
                }
            }
            else
            {
                _logger.ExtractError(responseWrapper, error);
            }
        }
        catch (HttpRequestException hre)
        {
            _logger.HandleHttpRequestException(hre, error);
        }
        catch (Exception ex)
        {
            _logger.HandleException(ex, error);
        }
        return planSummaryList;
    }

    public async Task<(List<HarvestYearPlanResponse>, Error?)> FetchHarvestYearPlansByFarmIdAsync(int harvestYear, int farmId)
    {
        List<HarvestYearPlanResponse> harvestYearPlanList = [];
        Error? error = null;
        try
        {
            HttpClient httpClient = await GetNMPAPIClient();
            var response = await httpClient.GetAsync(string.Format(ApiurlHelper.FetchHarvestYearPlansByFarmIdAPI, HttpUtility.UrlEncode(harvestYear.ToString()), HttpUtility.UrlEncode(farmId.ToString())));
            string result = await response.Content.ReadAsStringAsync();
            ResponseWrapper? responseWrapper = JsonConvert.DeserializeObject<ResponseWrapper>(result);
            if (response.IsSuccessStatusCode)
            {
                if (responseWrapper != null && responseWrapper.Data != null)
                {
                    var harvestYearPlanResponses = responseWrapper?.Data?.ToObject<List<HarvestYearPlanResponse>>();
                    harvestYearPlanList.AddRange(harvestYearPlanResponses);
                }
            }
            else
            {
                error = _logger.ExtractError(responseWrapper, error);
            }
        }
        catch (HttpRequestException hre)
        {
            error = _logger.HandleHttpRequestException(hre, error);
        }
        catch (Exception ex)
        {
            error = _logger.HandleException(ex, error);
        }
        return (harvestYearPlanList, error);
    }
    public async Task<(List<RecommendationHeader>, Error?)> FetchRecommendationByFieldIdAndYearAsync(int fieldId, int harvestYear)
    {
        List<RecommendationHeader> recommendationList = [];
        Error? error = null;
        try
        {
            HttpClient httpClient = await GetNMPAPIClient();
            var response = await httpClient.GetAsync(string.Format(ApiurlHelper.FetchRecommendationByFieldIdAndYearAPI, HttpUtility.UrlEncode(fieldId.ToString()), HttpUtility.UrlEncode(harvestYear.ToString())));
            string result = await response.Content.ReadAsStringAsync();
            ResponseWrapper? responseWrapper = JsonConvert.DeserializeObject<ResponseWrapper>(result);
            if (response.IsSuccessStatusCode)
            {
                if (responseWrapper != null && responseWrapper.Data != null)
                {
                    var recommendationsList = responseWrapper?.Data?.Recommendations.ToObject<List<RecommendationHeader>>();
                    if(recommendationsList != null)
                    {
                        recommendationList.AddRange(recommendationsList);
                    }                        
                }
            }
            else
            {
                error = _logger.ExtractError(responseWrapper, error);
            }
        }
        catch (HttpRequestException hre)
        {
            error = _logger.HandleHttpRequestException(hre, error);
        }
        catch (Exception ex)
        {
            error = _logger.HandleException(ex, error);
        }
        return (recommendationList, error);
    }

    public async Task<List<Crop>> FetchCropsByFieldIdAsync(int fieldId)
    {
        List<Crop> cropList = new List<Crop>();
        Error? error = null;
        try
        {
            HttpClient httpClient = await GetNMPAPIClient();
            var response = await httpClient.GetAsync(string.Format(ApiurlHelper.FetchCropsByFieldIdAPI, HttpUtility.UrlEncode(fieldId.ToString())));
            string result = await response.Content.ReadAsStringAsync();
            ResponseWrapper? responseWrapper = JsonConvert.DeserializeObject<ResponseWrapper>(result);
            if (response.IsSuccessStatusCode)
            {
                if (responseWrapper != null && responseWrapper.Data != null)
                {
                    var crops = responseWrapper?.Data?.Crops.records.ToObject<List<Crop>>();
                    cropList.AddRange(crops);
                }
            }
            else
            {
                _logger.ExtractError(responseWrapper, error);
            }
        }
        catch (HttpRequestException hre)
        {
            _logger.HandleHttpRequestException(hre, error);
        }
        catch (Exception ex)
        {
            _logger.HandleException(ex, error);
        }
        return cropList;
    }

    public async Task<decimal> FetchCropTypeDefaultYieldByCropTypeIdAsync(int cropTypeId, bool isScotland)
    {
      
        (List<CropTypeLinkingResponse> allCropTypes, Error? error) = await _cropTypeLinkingService.FetchCropTypeLinkingAsync();
        if (allCropTypes != null && allCropTypes.Count > 0 && error == null)
        {
            if (isScotland)
            {
                return allCropTypes.FirstOrDefault(c => c.CropTypeId == cropTypeId)?.DefaultYieldScotland ?? 0;
            }
            return allCropTypes.FirstOrDefault(c => c.CropTypeId == cropTypeId)?.DefaultYield ?? 0;
        }
        return new decimal();
        
    }

    public async Task<List<int>> FetchSecondCropListByFirstCropIdAsync(int firstCropTypeId, int rb209CountryId)
    {

        (List<SecondCropLinkingResponse> secondCropLinkingList, Error? error) = await FetchSecondCropListAsync();

        if (secondCropLinkingList != null && secondCropLinkingList.Count > 0 && error == null)
        {
            return secondCropLinkingList
                .Where(c =>
                    c.FirstCropID == firstCropTypeId &&
                    (c.RB209CountryID == rb209CountryId || c.RB209CountryID==(int)NMP.Commons.Enums.RB209Country.All))
                .Select(c => c.SecondCropID)
                .ToList();
        }

        return new List<int>();
    }
    public async Task<(HarvestYearResponseHeader?, Error?)> FetchHarvestYearPlansDetailsByFarmIdAsync(int harvestYear, int farmId)
    {
        HarvestYearResponseHeader? harvestYearPlan = new();
        Error? error = null;
        try
        {
            HttpClient httpClient = await GetNMPAPIClient();
            var response = await httpClient.GetAsync(string.Format(ApiurlHelper.FetchCropsOrganicinorganicdetailsByYearFarmIdAPI, HttpUtility.UrlEncode(harvestYear.ToString()), HttpUtility.UrlEncode(farmId.ToString())));
            string result = await response.Content.ReadAsStringAsync();
            ResponseWrapper? responseWrapper = JsonConvert.DeserializeObject<ResponseWrapper>(result);
            if (response.IsSuccessStatusCode)
            {
                if (responseWrapper != null && responseWrapper.Data != null)
                {
                    harvestYearPlan = responseWrapper?.Data?.ToObject<HarvestYearResponseHeader>();
                }
            }
            else
            {
                error = _logger.ExtractError(responseWrapper, error);
            }
        }
        catch (HttpRequestException hre)
        {
            error = _logger.HandleHttpRequestException(hre, error);
        }
        catch (Exception ex)
        {
            error = _logger.HandleException(ex, error);
        }
        return (harvestYearPlan, error);
    }

    public async Task<string?> FetchCropInfoOneQuestionByCropTypeIdAsync(int cropTypeId, int countryId)
    {
        string? cropInfoOneQuestion = null;
        Error? error = null;
        try
        {
            HttpClient httpClient = await GetNMPAPIClient();
            var response = await httpClient.GetAsync(string.Format(ApiurlHelper.FetchCropInfoOneQuestionByCropTypeIdAPI, HttpUtility.UrlEncode(cropTypeId.ToString()),countryId));
            string result = await response.Content.ReadAsStringAsync();
            ResponseWrapper? responseWrapper = JsonConvert.DeserializeObject<ResponseWrapper>(result);
            if (response.IsSuccessStatusCode)
            {
                if (responseWrapper != null && responseWrapper.Data != null)
                {
                    cropInfoOneQuestion = responseWrapper?.Data?.CropTypeQuestion.ToObject<string>();
                }
            }
            else
            {
                _logger.ExtractError(responseWrapper, error);
            }
        }
        catch (HttpRequestException hre)
        {
            _logger.HandleHttpRequestException(hre, error);
        }
        catch (Exception ex)
        {
            _logger.HandleException(ex, error);
        }
        return cropInfoOneQuestion;
    }
    public async Task<(ManagementPeriod?, Error?)> FetchManagementperiodByIdAsync(int id)
    {
        ManagementPeriod? managementPeriod = null;
        Error? error = null;
        try
        {
            HttpClient httpClient = await GetNMPAPIClient();
            var requestUrl = string.Format(ApiurlHelper.FetchManagementperiodByIdAPI, HttpUtility.UrlEncode(id.ToString()));
            var response = await httpClient.GetAsync(requestUrl);
            
            string result = await response.Content.ReadAsStringAsync();
            ResponseWrapper? responseWrapper = JsonConvert.DeserializeObject<ResponseWrapper>(result);
            if (response.IsSuccessStatusCode)
            {
                if (responseWrapper != null && responseWrapper.Data != null)
                {
                    managementPeriod = responseWrapper?.Data?.ManagementPeriods.ToObject<ManagementPeriod>();
                }
            }
            else
            {
                error = _logger.ExtractError(responseWrapper, error);
            }
        }
        catch (HttpRequestException hre)
        {
            error = _logger.HandleHttpRequestException(hre, error);
        }
        catch (Exception ex)
        {
            error = _logger.HandleException(ex, error);
        }
        return (managementPeriod, error);
    }
    public async Task<(Crop?, Error?)> FetchCropByIdAsync(int id)
    {
        Crop? crop = null;
        Error? error = null;
        try
        {
            HttpClient httpClient = await GetNMPAPIClient();
            var requestUrl = string.Format(ApiurlHelper.FetchCropByIdAPI, HttpUtility.UrlEncode(id.ToString()));
            var response = await httpClient.GetAsync(requestUrl);
            
            string result = await response.Content.ReadAsStringAsync();
            ResponseWrapper? responseWrapper = JsonConvert.DeserializeObject<ResponseWrapper>(result);
            if (response.IsSuccessStatusCode)
            {
                if (responseWrapper != null && responseWrapper.Data != null)
                {
                    crop = responseWrapper?.Data?.ToObject<Crop>();
                }
            }
            else
            {
                error = _logger.ExtractError(responseWrapper, error);
            }
        }
        catch (HttpRequestException hre)
        {
            error = _logger.HandleHttpRequestException(hre, error);
        }
        catch (Exception ex)
        {
            error = _logger.HandleException(ex, error);
        }

        return (crop, error);
    }
    public async Task<(string, Error?)> RemoveCropPlanAsync(List<int> cropIds)
    {
        var cropIdsRequest = new { cropIds };
        Error? error = null;
        string? message = string.Empty;
        try
        {
            HttpClient httpClient = await GetNMPAPIClient();
            var jsonContent = JsonConvert.SerializeObject(cropIdsRequest);
            var content = new StringContent(jsonContent, Encoding.UTF8, _applicationJson);
            var url = string.Format(ApiurlHelper.DeleteCropPlanByIdsAPI, "");
            var requestMessage = new HttpRequestMessage(HttpMethod.Delete, url)
            {
                Content = content
            };

            var response = await httpClient.SendAsync(requestMessage);
            
            string result = await response.Content.ReadAsStringAsync();
            ResponseWrapper? responseWrapper = JsonConvert.DeserializeObject<ResponseWrapper>(result);
            if (response.IsSuccessStatusCode && responseWrapper != null && responseWrapper.Data != null)
            {
                message = responseWrapper?.Data["message"].Value;
            }
            else
            {
                error = _logger.ExtractError(responseWrapper, error);
            }
        }
        catch (HttpRequestException hre)
        {
            error = _logger.HandleHttpRequestException(hre, error);
        }
        catch (Exception ex)
        {
            error = _logger.HandleException(ex, error);
        }
        return (message?? string.Empty, error);
    }
    public async Task<(bool, Error?)> IsCropsGroupNameExistForUpdateAsync(string cropIds, string cropGroupName, int year, int farmId)
    {
        bool isCropsGroupNameExist = false;
        Error? error = null;
        try
        {
            HttpClient httpClient = await GetNMPAPIClient();
            var requestUrl = string.Format(ApiurlHelper.FetchCropGroupNameByCropIdGroupNameAndYearAPI, HttpUtility.UrlEncode(cropIds), HttpUtility.UrlEncode(cropGroupName), HttpUtility.UrlEncode(year.ToString()), HttpUtility.UrlEncode(farmId.ToString()));
            var response = await httpClient.GetAsync(requestUrl);
            
            string result = await response.Content.ReadAsStringAsync();
            ResponseWrapper? responseWrapper = JsonConvert.DeserializeObject<ResponseWrapper>(result);
            if (response.IsSuccessStatusCode && responseWrapper != null && responseWrapper.Data)
            {
                isCropsGroupNameExist = true;
            }
            else
            {
                error = _logger.ExtractError(responseWrapper, error);
            }
        }
        catch (HttpRequestException hre)
        {
            error = _logger.HandleHttpRequestException(hre, error);
        }
        catch (Exception ex)
        {
            error = _logger.HandleException(ex, error);
        }

        return (isCropsGroupNameExist, error);
    }
    public async Task<(List<Crop>, Error)> UpdateCropAsync(string cropData)
    {
        List<Crop> crops = new List<Crop>();
        Error? error = null;
        try
        {
            HttpClient httpClient = await GetNMPAPIClient();
            var response = await httpClient.PutAsync(ApiurlHelper.UpdateCropAPI, new StringContent(cropData, Encoding.UTF8, _applicationJson));
            
            string result = await response.Content.ReadAsStringAsync();
            ResponseWrapper? responseWrapper = JsonConvert.DeserializeObject<ResponseWrapper>(result);
            if (response.IsSuccessStatusCode && responseWrapper != null && responseWrapper.Data != null && responseWrapper?.Data?.GetType().Name.ToLower() != _string)
            {
                var cropResponse = responseWrapper?.Data?.updatedCrops.ToObject<List<Crop>>();
                if (cropResponse != null)
                {
                    crops = cropResponse;
                }
            }
            else
            {
                error = _logger.ExtractError(responseWrapper, error);
            }
        }
        catch (HttpRequestException hre)
        {
            error = _logger.HandleHttpRequestException(hre, error);
        }
        catch (Exception ex)
        {
            error = _logger.HandleException(ex, error);
        }
        return (crops, error);
    }


    public async Task<(List<GrassGrowthClassResponse>, Error?)> FetchGrassGrowthClassAsync(List<int> fieldIds)
    {
        Error? error = null;        
        List<GrassGrowthClassResponse> grassGrowthClasses = new List<GrassGrowthClassResponse>();
        try
        {
            HttpClient httpClient = await GetNMPAPIClient();
            var url = ApiurlHelper.FetchGrassGrowthClassesAPI;
            HttpRequestMessage requestMessage = CreatePostRequestWithFieldIds(fieldIds, url);
            var response = await httpClient.SendAsync(requestMessage);
            string result = await response.Content.ReadAsStringAsync();
            ResponseWrapper? responseWrapper = JsonConvert.DeserializeObject<ResponseWrapper>(result);
            if (response.IsSuccessStatusCode)
            {
                if (responseWrapper != null && responseWrapper.Data != null)
                {
                    var grassGrowthClassList = responseWrapper?.Data?.ToObject<List<GrassGrowthClassResponse>>();
                    grassGrowthClasses.AddRange(grassGrowthClassList);
                }
            }
            else
            {
                error = _logger.ExtractError(responseWrapper, error);
            }
        }
        catch (HttpRequestException hre)
        {
            error = _logger.HandleHttpRequestException(hre, error);
        }
        catch (Exception ex)
        {
            error = _logger.HandleException(ex, error);
        }
        return (grassGrowthClasses, error);
    }

    public async Task<(List<ManagementPeriod>, Error)> FetchManagementperiodByCropIdAsync(int cropId, bool isShortSummary)
    {
        List<ManagementPeriod>? managementPeriodList = new List<ManagementPeriod>();
        Error? error = null;
        try
        {
            HttpClient httpClient = await GetNMPAPIClient();
            var requestUrl = string.Format(ApiurlHelper.FetchManagementPeriodByCropIdAPI, HttpUtility.UrlEncode(cropId.ToString()), HttpUtility.UrlEncode(isShortSummary.ToString()));
            var response = await httpClient.GetAsync(requestUrl);            
            string result = await response.Content.ReadAsStringAsync();
            ResponseWrapper? responseWrapper = JsonConvert.DeserializeObject<ResponseWrapper>(result);
            if (response.IsSuccessStatusCode && responseWrapper != null && responseWrapper.Data != null)
            {                
                managementPeriodList.AddRange(responseWrapper?.Data?.ManagementPeriods?.ToObject<List<ManagementPeriod>>());               
            }
            else
            {
                error = _logger.ExtractError(responseWrapper, error);
            }
        }
        catch (HttpRequestException hre)
        {
            error = _logger.HandleHttpRequestException(hre, error);
        }
        catch (Exception ex)
        {
            error = _logger.HandleException(ex, error);
        }
        return (managementPeriodList, error);
    }

    

    public async Task<(bool, Error)> CopyCropNutrientManagementPlanAsync(int farmID, int harvestYear, int copyYear, bool isOrganic, bool isFertiliser)
    {
        bool success = false;
        Error? error = null;
        try
        {
            var requestData = new
            {
                farmID,
                harvestYear,
                copyYear,
                isOrganic,
                isFertiliser
            };

            string jsonData = JsonConvert.SerializeObject(requestData);
            HttpClient httpClient = await GetNMPAPIClient();
            var response = await httpClient.PostAsync(ApiurlHelper.CopyCropNutrientManagementPlanAPI, new StringContent(jsonData, Encoding.UTF8, _applicationJson));
            
            string result = await response.Content.ReadAsStringAsync();
            ResponseWrapper? responseWrapper = JsonConvert.DeserializeObject<ResponseWrapper>(result);
            if (response.IsSuccessStatusCode && responseWrapper != null && responseWrapper.Data != null && responseWrapper?.Data?.GetType().Name.ToLower() != _string)
            {
                var cropResponses = responseWrapper?.Data?.Recommendations;
                if (cropResponses != null)
                {
                    success = true;
                }
            }
            else
            {
                error = _logger.ExtractError(responseWrapper, error);
            }
        }
        catch (HttpRequestException hre)
        {
            error = _logger.HandleHttpRequestException(hre, error);
        }
        catch (Exception ex)
        {
            error = _logger.HandleException(ex, error);
        }
        return (success, error);
    }

    public async Task<(bool, Error)> MergeCropAsync(string cropData)
    {
        bool success = false;
        Error? error = null;
        try
        {
            HttpClient httpClient = await GetNMPAPIClient();
            var response = await httpClient.PutAsync(ApiurlHelper.MergeCropAPI, new StringContent(cropData, Encoding.UTF8, _applicationJson));
            
            string result = await response.Content.ReadAsStringAsync();
            ResponseWrapper? responseWrapper = JsonConvert.DeserializeObject<ResponseWrapper>(result);
            if (response.IsSuccessStatusCode && responseWrapper != null && responseWrapper.Data != null && responseWrapper?.Data?.GetType().Name.ToLower() != _string)
            {
                success = responseWrapper?.Data;
            }
            else
            {
                error = _logger.ExtractError(responseWrapper, error);
            }
        }
        catch (HttpRequestException hre)
        {
            error = _logger.HandleHttpRequestException(hre, error);
        }
        catch (Exception ex)
        {
            error = _logger.HandleException(ex, error);
        }
        return (success, error);
    }
    public async Task<(List<Crop>, Error)> FetchCropPlanByFieldIdAndYearAsync(int fieldId, int year)
    {
        List<Crop> crops = new List<Crop>();
        Error? error = null;
        try
        {
            HttpClient httpClient = await GetNMPAPIClient();
            var requestUrl = string.Format(ApiurlHelper.FetchCropPlanByFieldIdAndYearAPI, HttpUtility.UrlEncode(fieldId.ToString()), HttpUtility.UrlEncode(year.ToString()));
            var response = await httpClient.GetAsync(requestUrl);
            
            string result = await response.Content.ReadAsStringAsync();
            ResponseWrapper? responseWrapper = JsonConvert.DeserializeObject<ResponseWrapper>(result);
            if (response.IsSuccessStatusCode)
            {
                if (responseWrapper != null && responseWrapper.Data != null)
                {
                    var cropList = responseWrapper?.Data?.ToObject<List<Crop>>();
                    crops.AddRange(cropList);
                }
            }
            else
            {
                error = _logger.ExtractError(responseWrapper, error);
            }
        }
        catch (HttpRequestException hre)
        {
            error = _logger.HandleHttpRequestException(hre, error);
        }
        catch (Exception ex)
        {
            error = _logger.HandleException(ex, error);
        }
        return (crops, error);
    }
    public async Task<bool> FetchIsPerennialByCropTypeIdAsync(int cropTypeId)
    {
        (List<CropTypeLinkingResponse> allCropTypes, Error? error) = await _cropTypeLinkingService.FetchCropTypeLinkingAsync();
        if (allCropTypes != null && allCropTypes.Count > 0 && error == null)
        {
            return allCropTypes.FirstOrDefault(c => c.CropTypeId == cropTypeId)?.IsPerennial ?? false;
        }
        return new bool();
    }
    public async Task<(List<SecondCropLinkingResponse>, Error?)> FetchSecondCropListAsync()
    {
        string cacheKey = "FetchSecondCropListAsync";
        var cached = await GetFromCacheAsync<List<SecondCropLinkingResponse>>(cacheKey);
        if (cached != null)
        {
            return (cached, null);
        }

        Error? error = null;
        List<SecondCropLinkingResponse>? secondCropLinkingResponse = new List<SecondCropLinkingResponse>();
        try
        {
            HttpClient httpClient = await GetNMPAPIClient();
            var response = await httpClient.GetAsync(ApiurlHelper.FetchSecondCropLinkingsAPI);

            string result = await response.Content.ReadAsStringAsync();
            ResponseWrapper? responseWrapper = JsonConvert.DeserializeObject<ResponseWrapper>(result);
            if (response.IsSuccessStatusCode && responseWrapper != null && responseWrapper.Data != null)
            {
                secondCropLinkingResponse = responseWrapper?.Data?.SecondCropLinkings.ToObject<List<SecondCropLinkingResponse>>();
                await SetCacheAsync(cacheKey, secondCropLinkingResponse);

            }
            else
            {
                error = _logger.ExtractError(responseWrapper, error);
            }
        }
        catch (HttpRequestException hre)
        {
            error = _logger.HandleHttpRequestException(hre, error);
        }
        catch (Exception ex)
        {
            error = _logger.HandleException(ex, error);
        }
        return (secondCropLinkingResponse, error);
    }

    public async Task<(List<GrassSiteClassResponse>, Error?)> FetchGrassSiteClassAsync(List<int> fieldIds)
    {
        Error? error = null;
        List<GrassSiteClassResponse> grassGrowthClasses = new List<GrassSiteClassResponse>();
        try
        {
            HttpClient httpClient = await GetNMPAPIClient();
            var url = ApiurlHelper.FetchGrassSiteClassesAPI;
            HttpRequestMessage requestMessage = CreatePostRequestWithFieldIds(fieldIds, url);
            var response = await httpClient.SendAsync(requestMessage);
            string result = await response.Content.ReadAsStringAsync();
            ResponseWrapper? responseWrapper = JsonConvert.DeserializeObject<ResponseWrapper>(result);
            if (response.IsSuccessStatusCode)
            {
                if (responseWrapper != null && responseWrapper.Data != null)
                {
                    var grassGrowthClassList = responseWrapper?.Data?.ToObject<List<GrassSiteClassResponse>>();
                    grassGrowthClasses.AddRange(grassGrowthClassList);
                }
            }
            else
            {
                error = _logger.ExtractError(responseWrapper, error);
            }
        }
        catch (HttpRequestException hre)
        {
            error = _logger.HandleHttpRequestException(hre, error);
        }
        catch (Exception ex)
        {
            error = _logger.HandleException(ex, error);
        }
        return (grassGrowthClasses, error);
    }

    public async Task<(List<GrassInPrevOrArableInNextYearResponse>?, Error?)> CheckIsGrassInPrevOrArableInNextYearAsync(List<Crop> crops, int year)
    {
        Error? error = null;
        List<GrassInPrevOrArableInNextYearResponse>? grassInPrevOrArableInNextYearList = null;
        try
        {
            HttpClient httpClient = await GetNMPAPIClient();
            var fieldIdsRequest = new
            {
                fieldIds = crops.Select(crop => new
                {
                    fieldId=crop.FieldID,
                    cropOrder=crop.CropOrder,
                }),
                year
            };
            var jsonContent = JsonConvert.SerializeObject(fieldIdsRequest);
            var response = await httpClient.PostAsync(ApiurlHelper.CheckIsGrassInPrevOrArableInNextYearAPI, new StringContent(jsonContent, Encoding.UTF8, _applicationJson));
            string result = await response.Content.ReadAsStringAsync();
            ResponseWrapper? responseWrapper = JsonConvert.DeserializeObject<ResponseWrapper>(result);
            if (response.IsSuccessStatusCode)
            {
                if (responseWrapper != null && responseWrapper.Data != null)
                {
                    var responseList = responseWrapper?.Data?.ToObject<List<GrassInPrevOrArableInNextYearResponse>>();
                    grassInPrevOrArableInNextYearList = new List<GrassInPrevOrArableInNextYearResponse>();
                    grassInPrevOrArableInNextYearList.AddRange(responseList);
                }
            }
            else
            {
                error = _logger.ExtractError(responseWrapper, error);
            }
        }
        catch (HttpRequestException hre)
        {
            error = _logger.HandleHttpRequestException(hre, error);
        }
        catch (Exception ex)
        {
            error = _logger.HandleException(ex, error);
        }
        return (grassInPrevOrArableInNextYearList, error);
    }

    private static HttpRequestMessage CreatePostRequestWithFieldIds(List<int> fieldIds, string url)
    {
        var fieldIdsRequest = new { fieldIds };
        var jsonContent = JsonConvert.SerializeObject(fieldIdsRequest);
        var content = new StringContent(jsonContent, Encoding.UTF8, _applicationJson);
        var requestMessage = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = content
        };
        return requestMessage;
    }
    public async Task<PlanViewModel?> LoadCropDataFromSession(string? cacheKey)
    {
        var cached = await GetFromCacheAsync<List<PlanViewModel>>(cacheKey);
        if (cached != null)
        {
            return cached.FirstOrDefault();
        }
        return null;
    }

    public async Task SetCropDataToSession(PlanViewModel field, string? cacheKey)
    {
        await SetCacheAsync(cacheKey, new List<PlanViewModel> { field });
    }
    public async Task RemoveCropDataFromSession(string? cacheKey)
    {
        await RemoveCacheAsync(cacheKey);

    }
}
