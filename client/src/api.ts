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
