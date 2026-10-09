import { AUTH_KEY } from "../constans/auth_key";

export function getIsAuthenticated() {
  return (
    window.localStorage.getItem(AUTH_KEY) === 'true' ||
    window.sessionStorage.getItem(AUTH_KEY) === 'true'
  )
}
