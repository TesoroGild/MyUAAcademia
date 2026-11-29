import axios from 'axios';
import { fail } from '../utils/serviceError.util';

const backend_url = import.meta.env.VITE_API_URL;

export const getFilesS = async (studentCode) => {
  try {
    const response = await axios.get(`${backend_url}/User/files/${studentCode}`, { withCredentials: true });
    return { success: true, files: response.data };
  } catch (error) { return fail(error); }
};

export const downloadStudentFileS = async (code, fileName) => {
  try {
    const response = await axios.get(
      `${backend_url}/User/test/StudentsAdmission/${code}/${fileName}`,
      { responseType: 'blob', withCredentials: true }
    );
    return { success: true, studentFile: response.data };
  } catch (error) { return fail(error); }
};