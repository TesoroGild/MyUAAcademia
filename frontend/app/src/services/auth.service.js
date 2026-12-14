import axios from "axios";
import { fail } from "../utils/serviceError.util";

const backend_url = import.meta.env.VITE_API_URL;

//CREATE
export const modifyPasswordS = async (changePwdCredentials) => {
  try {
    await axios.put(`${backend_url}/Auth/reset/password`, changePwdCredentials, { withCredentials: true });
    return { success: true };
  } catch (error) {
    return fail(error);
  }
};

export const modifyPassword1S = async (changePwdCredentials) => {
  try {
    await axios.put(`${backend_url}/Auth/reset/password2`, changePwdCredentials, { withCredentials: true });
    return { success: true, message: "" };
  } catch (error) {
    return fail(error);
  }
};

//READ
export const employeeLogin = async (credentials) => {
  try {
    const response = await axios.post(`${backend_url}/Auth/login`, credentials, { withCredentials: true });
    return { success: true, userConnected: response.data };
  } catch (error) {
    return fail(error);
  }
};

export const userLogin = async (credentials) => {
  try {
    const response = await axios.post(`${backend_url}/Auth/login2`, credentials, { withCredentials: true });
    return { success: true, userConnected: response.data };
  } catch (error) {
    return fail(error);
  }
};

export const demoLoginS = async (role) => {
  try {
    const response = await axios.post(`${backend_url}/Auth/demo-login`, { role }, { withCredentials: true });
    return { success: true, userConnected: response.data };
  } catch (error) {
    // Démo désactivée, compte inconnu, trop de tentatives : le back donne le message
    return fail(error, "Connexion impossible.");
  }
};

export const logoutS = async () => {
  try {
    const response = await axios.post(`${backend_url}/Auth/logout`, {}, { withCredentials: true });
    localStorage.clear();
    return { success: true, response: response.data };
  } catch (error) {
    return fail(error);
  }
};

export const getUserBySessionS = async () => {
  try {
    const response = await axios.get(`${backend_url}/Auth/reconnect`, { withCredentials: true });
    return { success: true, userConnected: response.data };
  } catch (error) {
    return fail(error);
  }
};

/* TODO : combine */
export const verifyUserForResetS = async (credentials) => {
  try {
    const response = await axios.post(`${backend_url}/Auth/prelogin`, credentials, { withCredentials: true });
    return { success: true, user: response.data };
  } catch (error) {
    return fail(error, "Utilisateur non trouvé");
  }
};

export const verifyUser1ForResetS = async (credentials) => {
  try {
    const response = await axios.post(`${backend_url}/Auth/prelogin2`, credentials, { withCredentials: true });
    return { success: true, user: response.data };
  } catch (error) {
    return fail(error, "Utilisateur non trouvé");
  }
};
