import { Api, type RequestResponse } from "./api/Api";

// online (production) el API elli ala Fly, w ala el PC el API el local
const API_URL = process.env.NODE_ENV === "production"
  ? "https://business-esbjerg-holiday-api.fly.dev"
  : "http://localhost:5252";

// object wahad lal app kollo, w kol talab byibaat el token elli el AuthProvider khazzano
export const api = new Api({
  baseUrl: API_URL,
  securityWorker: () => {
    const token = sessionStorage.getItem("token");
    return token ? { headers: { Authorization: `Bearer ${token}` } } : {};
  },
});

// el client byirmi el response lamma el status mish 2xx, w el server byibaat fiha ProblemDetails maa title
export function getErrorMessage(error: unknown): string {
  if (typeof error === "object" && error !== null && "error" in error) {
    const body: unknown = error.error;
    if (typeof body === "object" && body !== null && "title" in body && typeof body.title === "string") {
      return body.title;
    }
  }
  return "Something went wrong";
}

// 401 = el token khilis aw ghalat, fa lazem login min jdid
export function isExpired(error: unknown): boolean {
  return error instanceof Response && error.status === 401;
}

// el hsabat bnafs el kalimat elli bil API, w esmhom lal nas. hon marra wahde la kol el safhat
export const accounts: Record<string, string> = { weeks1to5: "Weeks 1-5", week6: "Week 6" };
export const kinds: Record<string, string> = { holiday: "Holiday", cancel: "Cancel a holiday", transfer: "Transfer hours" };
export const statuses: Record<string, string> = { waiting: "Waiting", approved: "Approved", declined: "Declined", cancelled: "Cancelled" };
export const roles: Record<string, string> = { employee: "Employee", accountant: "Accountant", owner: "Owner" };

// el tarikh bas bala el saa: "2026-12-07T00:00:00" btsir "2026-12-07". lal khanat wel muqarane
export function day(value: string | null | undefined) {
  return value?.slice(0, 10) ?? "";
}

// lal nas "2026-12-24" byiban "24/12/2026": el yom, el shahr, el sana, mitl Danmark
export function showDay(value: string | null | undefined) {
  if (!value) return "";
  const [year, month, date] = day(value).split("-");
  return `${date}/${month}/${year}`;
}

// "2026-12-24" min Date. mish toISOString(): hadi bi UTC, w nuss el leil bi Danmark byirja yom la wara
export function dateText(date: Date) {
  const month = String(date.getMonth() + 1).padStart(2, "0");
  const dayOfMonth = String(date.getDate()).padStart(2, "0");
  return `${date.getFullYear()}-${month}-${dayOfMonth}`;
}

// "11/12/2026 by Lone Madsen". el waqt bijji bi UTC, fa bnhawwlo la yom el PC qabl ma nwarjih
export function whenAndWho(time: string | null | undefined, name: string | null | undefined) {
  return time ? `${showDay(dateText(new Date(time)))} by ${name}` : "";
}

// ijaza aw ilgha: el ayyam; naql: el saat
export function daysOrHours(request: RequestResponse) {
  return request.kind === "transfer"
    ? `${request.hours?.toFixed(2)} h`
    : `${showDay(request.firstDay)} to ${showDay(request.lastDay)}`;
}
