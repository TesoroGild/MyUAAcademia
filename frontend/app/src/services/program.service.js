import axios from "axios";
import { fail } from "../utils/serviceError.util";

const backend_url = import.meta.env.VITE_API_URL;

//Create
export const createProgramS = async (programToCreate) => {
  try {
    const response = await axios.post(`${backend_url}/Program/program`, programToCreate, { withCredentials: true });
    // { success } explicite : la page ne doit pas prendre un refus pour un succès
    return { success: true, program: response.data };
  } catch (error) {
    return fail(error);
  }
};

export const respondToApplicationsS = async (payload) => {
  try {
    const response = await axios.post(`${backend_url}/UserProgram/applications/respond`, payload, {
      withCredentials: true,
    });
    return { success: true, data: response.data };
  } catch (error) {
    return fail(error);
  }
};

export const applyToProgramsS = async (titles) => {
  try {
    const response = await axios.post(
      `${backend_url}/UserProgram/applications/apply`,
      { titles },
      { withCredentials: true },
    );
    return { success: true, data: response.data };
  } catch (error) {
    return fail(error);
  }
};

export const createApplicationsForStudentS = async ({ permanentCode, titles }) => {
  try {
    const response = await axios.post(
      `${backend_url}/UserProgram/applications/create-for-student`,
      { permanentCode, titles },
      { withCredentials: true },
    );
    return { success: true, data: response.data };
  } catch (error) {
    return fail(error);
  }
};

//Read
export const getProgramsS = async () => {
  try {
    const response = await axios.get(`${backend_url}/Program/programs`);
    return response.data;
  } catch (error) {
    return fail(error);
  }
};

export const getProgramsByGradeS = async (grade) => {
  try {
    const response = await axios.get(`${backend_url}/Program/programs/${grade}`);
    return {
      success: true,
      programs: response.data,
    };
  } catch (error) {
    return fail(error);
  }
};

export const getStudentProgramsS = async (permanentcode) => {
  try {
    const response = await axios.get(`${backend_url}/Program/${permanentcode}`, { withCredentials: true });
    return {
      success: true,
      programs: response.data,
    };
  } catch (error) {
    return fail(error);
  }
};

export const getMyApplicationsS = async () => {
  try {
    const response = await axios.get(`${backend_url}/UserProgram/applications/me`, { withCredentials: true });
    return { success: true, programs: response.data?.programs ?? response.data };
  } catch (error) {
    return fail(error);
  }
};

//Update
export const reviewApplicationsS = async (payload) => {
  try {
    const response = await axios.post(`${backend_url}/UserProgram/applications/review`, payload, {
      withCredentials: true,
    });
    return { success: true, data: response.data };
  } catch (error) {
    return fail(error);
  }
};

//Delete
