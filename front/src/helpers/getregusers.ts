import { USERS_KEY } from "../constans/users_key";
import { User } from "../types/user";
import { readStorage } from "./readstorages";

export function getRegisteredUsers() {
  return readStorage<User[]>(USERS_KEY, [])
}
