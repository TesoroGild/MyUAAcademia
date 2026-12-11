import axios from "axios";
import { fail } from "../utils/serviceError.util";

const backend_url = import.meta.env.VITE_API_URL;

export const getFilesS = async (studentCode) => {
  try {
    const response = await axios.get(`${backend_url}/User/files/${studentCode}`, { withCredentials: true });
    return { success: true, files: response.data };
  } catch (error) {
    return fail(error);
  }
};

export const viewStudentFileS = async (code, fileName) => {
  try {
    const response = await axios.get(`${backend_url}/User/files/${code}/${encodeURIComponent(fileName)}/view`, {
      responseType: "blob",
      withCredentials: true,
    });
    return { success: true, file: response.data };
  } catch (error) {
    if (error.response?.data instanceof Blob) {
      try {
        const body = JSON.parse(await error.response.data.text());
        return {
          success: false,
          status: error.response.status,
          code: body.code,
          message: body.message ?? "Impossible d'afficher ce document.",
        };
      } catch {
        /* corps non JSON : on retombe sur fail() */
      }
    }
    return fail(error, "Impossible d'afficher ce document.");
  }
};
