import { Api } from "./api/Api";

// address el API ala el PC; online byitghayyar lamma nnashir
const API_URL = "http://localhost:5252";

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

// el tarikh bas bala el saa: "2026-12-07T00:00:00" btsir "2026-12-07"
export function day(value: string | null | undefined) {
  return value?.slice(0, 10) ?? "";
}
