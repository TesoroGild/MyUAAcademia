import axios from 'axios';
import { fail } from '../utils/serviceError.util';

const backend_url = import.meta.env.VITE_API_URL;

//Create
export const createProgramS = async (programToCreate) => {
    try {
        const response = await axios.post(`${backend_url}/Program/program`, programToCreate, {withCredentials: true});
        return response.data;
    } catch (error) {
        if (error.response) {
            return {
                success: false,
                message: error.response.data[""]?.[0] || error.response?.data?.message
            };
        }

        return { success: false, message: "Impossible de contacter le serveur" };
    }
}

export const programRegistrationS = async (requestParams) => {
    try {
        const response = await axios.post(`${backend_url}/UserProgram/employee-register-student`, requestParams, {withCredentials: true});
        return response.data;
    } catch (error) {
        if (error.response) {
            return {
                success: false,
                message: error.response.data[""]?.[0] || error.response?.data?.message
            };
        }

        return { success: false, message: "Impossible de contacter le serveur" };
    }
}

export const respondToApplicationsS = async (payload) => {
  try {
    const response = await axios.post(`${backend_url}/Program/applications/respond`, payload, { withCredentials: true });
    return { success: true, data: response.data };
  } catch (error) { return fail(error); }
};

export const applyToProgramsS = async (titles) => {
  try {
    const response = await axios.post(`${backend_url}/Program/applications/apply`, { titles }, { withCredentials: true });
    return { success: true, data: response.data };
  } catch (error) { return fail(error); }
};

export const createApplicationsForStudentS = async ({ permanentCode, titles }) => {
  try {
    const response = await axios.post(`${backend_url}/Program/applications/create-for-student`, { permanentCode, titles }, { withCredentials: true });
    return { success: true, data: response.data };
  } catch (error) { return fail(error); }
};


//Read
export const getProgramsS = async () => {
    try {
        const response = await axios.get(`${backend_url}/Program/programs`);
        return response.data;
    } catch (error) {
        if (error.response) {
            return {
                success: false,
                message: error.response.data[""]?.[0] || error.response?.data?.message
            };
        }

        return { success: false, message: "Impossible de contacter le serveur" };
    }
}

export const getProgramsByGradeS = async (grade) => {
    try {
        const response = await axios.get(`${backend_url}/Program/programs/${grade}`);
        return {
            success: true, 
            programs: response.data
        }
    } catch (error) {
        if (error.response) {
            return {
                success: false,
                message: error.response.data[""]?.[0] || error.response?.data?.message
            };
        }

        return { success: false, message: "Impossible de contacter le serveur" };
    }
}

export const getStudentProgramsS = async (permanentcode) => {
    try {
        const response = await axios.get(`${backend_url}/Program/${permanentcode}`, {withCredentials: true});
        return {
            success: true, 
            programs: response.data
        };
    } catch (error) {
        if (error.response) {
            return {
                success: false,
                message: error.response.data[""]?.[0] || error.response?.data?.message
            };
        }

        return { success: false, message: "Impossible de contacter le serveur" };
    }
}

export const getMyApplicationsS = async () => {
  try {
    const response = await axios.get(`${backend_url}/UserProgram/applications/me`, { withCredentials: true });
    console.log(response)
    return { success: true, programs: response.data?.programs ?? response.data };
  } catch (error) { return fail(error); }
};


//Update
export const reviewApplicationsS = async (payload) => {
  try {
    const response = await axios.post(`${backend_url}/UserProgram/applications/review`, payload, { withCredentials: true });
    return { success: true, data: response.data };
  } catch (error) { return fail(error); }
};


//Delete
