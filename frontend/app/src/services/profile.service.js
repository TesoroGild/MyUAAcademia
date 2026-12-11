import axios from "axios";
import { fail } from "../utils/serviceError.util";

const backend_url = import.meta.env.VITE_API_URL;

export const update = async (profileToModify) => {
  try {
    const response = await axios.put(`${backend_url}/User/students`, profileToModify, { withCredentials: true });
    return { success: true, student: response.data };
  } catch (error) {
    return fail(error, "Erreur lors de la modification du profil.");
  }
};

export const updateUser = async (profileToModify) => {
  try {
    const response = await axios.put(`${backend_url}/Employee/users`, profileToModify, { withCredentials: true });
    return { success: true, employee: response.data };
  } catch (error) {
    return fail(error, "Erreur lors de la modification de l'employé.");
  }
};
