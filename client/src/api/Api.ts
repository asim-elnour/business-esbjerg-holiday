/* eslint-disable */
/* tslint:disable */
// @ts-nocheck
/*
 * ---------------------------------------------------------------
 * ## THIS FILE WAS GENERATED VIA SWAGGER-TYPESCRIPT-API        ##
 * ##                                                           ##
 * ## AUTHOR: acacode                                           ##
 * ## SOURCE: https://github.com/acacode/swagger-typescript-api ##
 * ---------------------------------------------------------------
 */

export interface LoginResponse {
  token: string;
}

export interface LoginRequest {
  email: string;
  password: string;
}

export interface UserResponse {
  /** @format guid */
  id: string;
  email: string;
  name: string;
  role: string;
  /** @format date-time */
  firstDay: string;
  /** @format date-time */
  lastDay?: string | null;
}

export interface BalanceResponse {
  account: string;
  /** @format decimal */
  today: number;
  /** @format decimal */
  onDate: number;
  /** @format decimal */
  owed?: number | null;
  expiries: Expiry[];
}

export interface Expiry {
  /** @format date-time */
  date: string;
  /** @format decimal */
  hoursLeft: number;
}

export interface EmployeeBalancesResponse {
  /** @format guid */
  userId: string;
  name: string;
  /** @format date-time */
  lastDay?: string | null;
  accounts: BalanceResponse[];
}

export interface RequestResponse {
  /** @format guid */
  id: string;
  kind: string;
  account: string;
  /** @format date-time */
  firstDay?: string | null;
  /** @format date-time */
  lastDay?: string | null;
  /** @format guid */
  cancelsId?: string | null;
  /** @format decimal */
  hours?: number | null;
  status: string;
  /** @format date-time */
  askedAt: string;
  /** @format date-time */
  decidedAt?: string | null;
}

export interface AskRequest {
  account: string;
  /** @format date-time */
  firstDay?: string | null;
  /** @format date-time */
  lastDay?: string | null;
}

export interface WaitingResponse {
  name: string;
  request: RequestResponse;
  warnings: string[];
}

export interface CalendarRow {
  /** @format guid */
  userId: string;
  name: string;
  days: string[];
}

export interface SettingResponse {
  /** @format guid */
  id: string;
  name: string;
  /** @format decimal */
  value: number;
  /** @format date-time */
  validFrom: string;
  /** @format date-time */
  deletedAt?: string | null;
  deletedByName?: string | null;
}

export interface AddSettingRequest {
  name: string;
  /** @format decimal */
  value: number;
  /** @format date-time */
  validFrom?: string | null;
}

export interface DayOffResponse {
  /** @format guid */
  id: string;
  /** @format date-time */
  day: string;
  name: string;
  /** @format date-time */
  deletedAt?: string | null;
  deletedByName?: string | null;
}

export interface AddDayOffRequest {
  /** @format date-time */
  day?: string | null;
  name: string;
}

export interface CreateUserRequest {
  email: string;
  name: string;
  password: string;
  role: string;
  /** @format date-time */
  firstDay?: string | null;
  week?: WorkWeek | null;
}

export interface WorkWeek {
  /** @format duration */
  mondayFrom?: string | null;
  /** @format duration */
  mondayTo?: string | null;
  /** @format duration */
  tuesdayFrom?: string | null;
  /** @format duration */
  tuesdayTo?: string | null;
  /** @format duration */
  wednesdayFrom?: string | null;
  /** @format duration */
  wednesdayTo?: string | null;
  /** @format duration */
  thursdayFrom?: string | null;
  /** @format duration */
  thursdayTo?: string | null;
  /** @format duration */
  fridayFrom?: string | null;
  /** @format duration */
  fridayTo?: string | null;
}

export interface SetLastDayRequest {
  /** @format guid */
  userId: string;
  /** @format date-time */
  lastDay?: string | null;
}

export interface ScheduleResponse {
  /** @format guid */
  id: string;
  /** @format guid */
  userId: string;
  /** @format date-time */
  validFrom: string;
  week: WorkWeek;
  /** @format date-time */
  createdAt: string;
  createdByName: string;
}

export interface AddScheduleRequest {
  /** @format guid */
  userId: string;
  /** @format date-time */
  validFrom?: string | null;
  week: WorkWeek;
}

export interface BalancesGetMineParams {
  /** @format date-time */
  date?: string | null;
}

export interface RequestsAskCancelParams {
  /** @format guid */
  holidayId?: string;
}

export interface RequestsAskTransferParams {
  /** @format decimal */
  hours?: number;
}

export interface RequestsApproveParams {
  /** @format guid */
  requestId?: string;
}

export interface RequestsDeclineParams {
  /** @format guid */
  requestId?: string;
}

export interface RequestsGetCalendarParams {
  /** @format int32 */
  year?: number;
  /** @format int32 */
  month?: number;
}

export interface SettingsDeleteSettingParams {
  /** @format guid */
  settingId?: string;
}

export interface SettingsDeleteDayOffParams {
  /** @format guid */
  dayOffId?: string;
}

export interface UsersGetSchedulesParams {
  /** @format guid */
  userId?: string;
}

export type QueryParamsType = Record<string | number, any>;
export type ResponseFormat = keyof Omit<Body, "body" | "bodyUsed">;

export interface FullRequestParams extends Omit<RequestInit, "body"> {
  /** set parameter to `true` for call `securityWorker` for this request */
  secure?: boolean;
  /** request path */
  path: string;
  /** content type of request body */
  type?: ContentType;
  /** query params */
  query?: QueryParamsType;
  /** format of response (i.e. response.json() -> format: "json") */
  format?: ResponseFormat;
  /** request body */
  body?: unknown;
  /** base url */
  baseUrl?: string;
  /** request cancellation token */
  cancelToken?: CancelToken;
}

export type RequestParams = Omit<
  FullRequestParams,
  "body" | "method" | "query" | "path"
>;

export interface ApiConfig<SecurityDataType = unknown> {
  baseUrl?: string;
  baseApiParams?: Omit<RequestParams, "baseUrl" | "cancelToken" | "signal">;
  securityWorker?: (
    securityData: SecurityDataType | null,
  ) => Promise<RequestParams | void> | RequestParams | void;
  customFetch?: typeof fetch;
}

export interface HttpResponse<D extends unknown, E extends unknown = unknown>
  extends Response {
  data: D;
  error: E;
}

type CancelToken = Symbol | string | number;

export enum ContentType {
  Json = "application/json",
  JsonApi = "application/vnd.api+json",
  FormData = "multipart/form-data",
  UrlEncoded = "application/x-www-form-urlencoded",
  Text = "text/plain",
}

export class HttpClient<SecurityDataType = unknown> {
  public baseUrl: string = "http://localhost:5252";
  private securityData: SecurityDataType | null = null;
  private securityWorker?: ApiConfig<SecurityDataType>["securityWorker"];
  private abortControllers = new Map<CancelToken, AbortController>();
  private customFetch = (...fetchParams: Parameters<typeof fetch>) =>
    fetch(...fetchParams);

  private baseApiParams: RequestParams = {
    credentials: "same-origin",
    headers: {},
    redirect: "follow",
    referrerPolicy: "no-referrer",
  };

  constructor(apiConfig: ApiConfig<SecurityDataType> = {}) {
    Object.assign(this, apiConfig);
  }

  public setSecurityData = (data: SecurityDataType | null) => {
    this.securityData = data;
  };

  protected encodeQueryParam(key: string, value: any) {
    const encodedKey = encodeURIComponent(key);
    return `${encodedKey}=${encodeURIComponent(typeof value === "number" ? value : `${value}`)}`;
  }

  protected addQueryParam(query: QueryParamsType, key: string) {
    return this.encodeQueryParam(key, query[key]);
  }

  protected addArrayQueryParam(query: QueryParamsType, key: string) {
    const value = query[key];
    return value.map((v: any) => this.encodeQueryParam(key, v)).join("&");
  }

  protected toQueryString(rawQuery?: QueryParamsType): string {
    const query = rawQuery || {};
    const keys = Object.keys(query).filter(
      (key) => "undefined" !== typeof query[key],
    );
    return keys
      .map((key) =>
        Array.isArray(query[key])
          ? this.addArrayQueryParam(query, key)
          : this.addQueryParam(query, key),
      )
      .join("&");
  }

  protected addQueryParams(rawQuery?: QueryParamsType): string {
    const queryString = this.toQueryString(rawQuery);
    return queryString ? `?${queryString}` : "";
  }

  private contentFormatters: Record<ContentType, (input: any) => any> = {
    [ContentType.Json]: (input: any) =>
      input !== null && (typeof input === "object" || typeof input === "string")
        ? JSON.stringify(input)
        : input,
    [ContentType.JsonApi]: (input: any) =>
      input !== null && (typeof input === "object" || typeof input === "string")
        ? JSON.stringify(input)
        : input,
    [ContentType.Text]: (input: any) =>
      input !== null && typeof input !== "string"
        ? JSON.stringify(input)
        : input,
    [ContentType.FormData]: (input: any) => {
      if (input instanceof FormData) {
        return input;
      }

      return Object.keys(input || {}).reduce((formData, key) => {
        const property = input[key];
        formData.append(
          key,
          property instanceof Blob
            ? property
            : typeof property === "object" && property !== null
              ? JSON.stringify(property)
              : `${property}`,
        );
        return formData;
      }, new FormData());
    },
    [ContentType.UrlEncoded]: (input: any) => this.toQueryString(input),
  };

  protected mergeRequestParams(
    params1: RequestParams,
    params2?: RequestParams,
  ): RequestParams {
    return {
      ...this.baseApiParams,
      ...params1,
      ...(params2 || {}),
      headers: {
        ...(this.baseApiParams.headers || {}),
        ...(params1.headers || {}),
        ...((params2 && params2.headers) || {}),
      },
    };
  }

  protected createAbortSignal = (
    cancelToken: CancelToken,
  ): AbortSignal | undefined => {
    if (this.abortControllers.has(cancelToken)) {
      const abortController = this.abortControllers.get(cancelToken);
      if (abortController) {
        return abortController.signal;
      }
      return void 0;
    }

    const abortController = new AbortController();
    this.abortControllers.set(cancelToken, abortController);
    return abortController.signal;
  };

  public abortRequest = (cancelToken: CancelToken) => {
    const abortController = this.abortControllers.get(cancelToken);

    if (abortController) {
      abortController.abort();
      this.abortControllers.delete(cancelToken);
    }
  };

  public request = async <T = any, E = any>({
    body,
    secure,
    path,
    type,
    query,
    format,
    baseUrl,
    cancelToken,
    ...params
  }: FullRequestParams): Promise<T> => {
    const secureParams =
      ((typeof secure === "boolean" ? secure : this.baseApiParams.secure) &&
        this.securityWorker &&
        (await this.securityWorker(this.securityData))) ||
      {};
    const requestParams = this.mergeRequestParams(params, secureParams);
    const queryString = query && this.toQueryString(query);
    const payloadFormatter = this.contentFormatters[type || ContentType.Json];
    const responseFormat = format || requestParams.format;

    return this.customFetch(
      `${baseUrl || this.baseUrl || ""}${path}${queryString ? `?${queryString}` : ""}`,
      {
        ...requestParams,
        headers: {
          ...(requestParams.headers || {}),
          ...(type && type !== ContentType.FormData
            ? { "Content-Type": type }
            : {}),
        },
        signal:
          (cancelToken
            ? this.createAbortSignal(cancelToken)
            : requestParams.signal) || null,
        body:
          typeof body === "undefined" || body === null
            ? null
            : payloadFormatter(body),
      },
    ).then(async (response) => {
      const r = response as HttpResponse<T, E>;
      r.data = null as unknown as T;
      r.error = null as unknown as E;

      const responseToParse = responseFormat ? response.clone() : response;
      const data = !responseFormat
        ? r
        : await responseToParse[responseFormat]()
            .then((data) => {
              if (r.ok) {
                r.data = data;
              } else {
                r.error = data;
              }
              return r;
            })
            .catch((e) => {
              r.error = e;
              return r;
            });

      if (cancelToken) {
        this.abortControllers.delete(cancelToken);
      }

      if (!response.ok) throw data;
      return data.data;
    });
  };
}

/**
 * @title Holiday API
 * @version 1.0.0
 * @baseUrl http://localhost:5252
 */
export class Api<
  SecurityDataType extends unknown,
> extends HttpClient<SecurityDataType> {
  auth = {
    /**
     * No description
     *
     * @tags Auth
     * @name AuthLogin
     * @request POST:/Auth/Login
     * @secure
     */
    authLogin: (data: LoginRequest, params: RequestParams = {}) =>
      this.request<LoginResponse, any>({
        path: `/Auth/Login`,
        method: "POST",
        body: data,
        secure: true,
        type: ContentType.Json,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Auth
     * @name AuthMe
     * @request GET:/Auth/Me
     * @secure
     */
    authMe: (params: RequestParams = {}) =>
      this.request<UserResponse, any>({
        path: `/Auth/Me`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),
  };
  balances = {
    /**
     * No description
     *
     * @tags Balances
     * @name BalancesGetMine
     * @request GET:/Balances/GetMine
     * @secure
     */
    balancesGetMine: (
      query: BalancesGetMineParams = {},
      params: RequestParams = {},
    ) =>
      this.request<BalanceResponse[], any>({
        path: `/Balances/GetMine`,
        method: "GET",
        query: query,
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Balances
     * @name BalancesGetAll
     * @request GET:/Balances/GetAll
     * @secure
     */
    balancesGetAll: (params: RequestParams = {}) =>
      this.request<EmployeeBalancesResponse[], any>({
        path: `/Balances/GetAll`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),
  };
  requests = {
    /**
     * No description
     *
     * @tags Requests
     * @name RequestsAsk
     * @request POST:/Requests/Ask
     * @secure
     */
    requestsAsk: (data: AskRequest, params: RequestParams = {}) =>
      this.request<RequestResponse, any>({
        path: `/Requests/Ask`,
        method: "POST",
        body: data,
        secure: true,
        type: ContentType.Json,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Requests
     * @name RequestsAskCancel
     * @request POST:/Requests/AskCancel
     * @secure
     */
    requestsAskCancel: (
      query: RequestsAskCancelParams = {},
      params: RequestParams = {},
    ) =>
      this.request<RequestResponse, any>({
        path: `/Requests/AskCancel`,
        method: "POST",
        query: query,
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Requests
     * @name RequestsAskTransfer
     * @request POST:/Requests/AskTransfer
     * @secure
     */
    requestsAskTransfer: (
      query: RequestsAskTransferParams = {},
      params: RequestParams = {},
    ) =>
      this.request<RequestResponse, any>({
        path: `/Requests/AskTransfer`,
        method: "POST",
        query: query,
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Requests
     * @name RequestsGetMine
     * @request GET:/Requests/GetMine
     * @secure
     */
    requestsGetMine: (params: RequestParams = {}) =>
      this.request<RequestResponse[], any>({
        path: `/Requests/GetMine`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Requests
     * @name RequestsGetWaiting
     * @request GET:/Requests/GetWaiting
     * @secure
     */
    requestsGetWaiting: (params: RequestParams = {}) =>
      this.request<WaitingResponse[], any>({
        path: `/Requests/GetWaiting`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Requests
     * @name RequestsApprove
     * @request PATCH:/Requests/Approve
     * @secure
     */
    requestsApprove: (
      query: RequestsApproveParams = {},
      params: RequestParams = {},
    ) =>
      this.request<RequestResponse, any>({
        path: `/Requests/Approve`,
        method: "PATCH",
        query: query,
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Requests
     * @name RequestsDecline
     * @request PATCH:/Requests/Decline
     * @secure
     */
    requestsDecline: (
      query: RequestsDeclineParams = {},
      params: RequestParams = {},
    ) =>
      this.request<RequestResponse, any>({
        path: `/Requests/Decline`,
        method: "PATCH",
        query: query,
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Requests
     * @name RequestsGetCalendar
     * @request GET:/Requests/GetCalendar
     * @secure
     */
    requestsGetCalendar: (
      query: RequestsGetCalendarParams = {},
      params: RequestParams = {},
    ) =>
      this.request<CalendarRow[], any>({
        path: `/Requests/GetCalendar`,
        method: "GET",
        query: query,
        secure: true,
        format: "json",
        ...params,
      }),
  };
  settings = {
    /**
     * No description
     *
     * @tags Settings
     * @name SettingsAddSetting
     * @request POST:/Settings/AddSetting
     * @secure
     */
    settingsAddSetting: (data: AddSettingRequest, params: RequestParams = {}) =>
      this.request<SettingResponse, any>({
        path: `/Settings/AddSetting`,
        method: "POST",
        body: data,
        secure: true,
        type: ContentType.Json,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Settings
     * @name SettingsGetSettings
     * @request GET:/Settings/GetSettings
     * @secure
     */
    settingsGetSettings: (params: RequestParams = {}) =>
      this.request<SettingResponse[], any>({
        path: `/Settings/GetSettings`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Settings
     * @name SettingsDeleteSetting
     * @request DELETE:/Settings/DeleteSetting
     * @secure
     */
    settingsDeleteSetting: (
      query: SettingsDeleteSettingParams = {},
      params: RequestParams = {},
    ) =>
      this.request<void, any>({
        path: `/Settings/DeleteSetting`,
        method: "DELETE",
        query: query,
        secure: true,
        ...params,
      }),

    /**
     * No description
     *
     * @tags Settings
     * @name SettingsAddDayOff
     * @request POST:/Settings/AddDayOff
     * @secure
     */
    settingsAddDayOff: (data: AddDayOffRequest, params: RequestParams = {}) =>
      this.request<DayOffResponse, any>({
        path: `/Settings/AddDayOff`,
        method: "POST",
        body: data,
        secure: true,
        type: ContentType.Json,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Settings
     * @name SettingsDeleteDayOff
     * @request DELETE:/Settings/DeleteDayOff
     * @secure
     */
    settingsDeleteDayOff: (
      query: SettingsDeleteDayOffParams = {},
      params: RequestParams = {},
    ) =>
      this.request<void, any>({
        path: `/Settings/DeleteDayOff`,
        method: "DELETE",
        query: query,
        secure: true,
        ...params,
      }),

    /**
     * No description
     *
     * @tags Settings
     * @name SettingsGetDaysOff
     * @request GET:/Settings/GetDaysOff
     * @secure
     */
    settingsGetDaysOff: (params: RequestParams = {}) =>
      this.request<DayOffResponse[], any>({
        path: `/Settings/GetDaysOff`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),
  };
  users = {
    /**
     * No description
     *
     * @tags Users
     * @name UsersCreate
     * @request POST:/Users/Create
     * @secure
     */
    usersCreate: (data: CreateUserRequest, params: RequestParams = {}) =>
      this.request<UserResponse, any>({
        path: `/Users/Create`,
        method: "POST",
        body: data,
        secure: true,
        type: ContentType.Json,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Users
     * @name UsersGetAll
     * @request GET:/Users/GetAll
     * @secure
     */
    usersGetAll: (params: RequestParams = {}) =>
      this.request<UserResponse[], any>({
        path: `/Users/GetAll`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Users
     * @name UsersSetLastDay
     * @request PATCH:/Users/SetLastDay
     * @secure
     */
    usersSetLastDay: (data: SetLastDayRequest, params: RequestParams = {}) =>
      this.request<UserResponse, any>({
        path: `/Users/SetLastDay`,
        method: "PATCH",
        body: data,
        secure: true,
        type: ContentType.Json,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Users
     * @name UsersAddSchedule
     * @request POST:/Users/AddSchedule
     * @secure
     */
    usersAddSchedule: (data: AddScheduleRequest, params: RequestParams = {}) =>
      this.request<ScheduleResponse, any>({
        path: `/Users/AddSchedule`,
        method: "POST",
        body: data,
        secure: true,
        type: ContentType.Json,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Users
     * @name UsersGetSchedules
     * @request GET:/Users/GetSchedules
     * @secure
     */
    usersGetSchedules: (
      query: UsersGetSchedulesParams = {},
      params: RequestParams = {},
    ) =>
      this.request<ScheduleResponse[], any>({
        path: `/Users/GetSchedules`,
        method: "GET",
        query: query,
        secure: true,
        format: "json",
        ...params,
      }),
  };
}
