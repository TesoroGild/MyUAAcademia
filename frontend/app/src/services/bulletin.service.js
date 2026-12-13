import axios from "axios";
import { fail } from "../utils/serviceError.util";

const backend_url = import.meta.env.VITE_API_URL;

export const addNotesS = async (studentsNotesGrades) => {
  try {
    await axios.put(`${backend_url}/Bulletin/bulletins`, studentsNotesGrades, { withCredentials: true });
    return { success: true };
  } catch (error) {
    return fail(error);
  }
};

//READ
export const getStudentBulletinS = async (permanentCode) => {
  try {
    const response = await axios.get(`${backend_url}/Bulletin/bulletin/${permanentCode}`, { withCredentials: true });
    return response.data;
  } catch (error) {
    return fail(error);
  }
};

export const getCourseGradeS = async (studentCourse) => {
  try {
    const response = await axios.post(`${backend_url}/Bulletin/course-mention`, studentCourse, {
      withCredentials: true,
    });
    return {
      success: true,
      user: response.data,
    };
  } catch (error) {
    return fail(error, "Aucune note trouvée pour ce cours.");
  }
};
