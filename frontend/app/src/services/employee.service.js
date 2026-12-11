import axios from "axios";
import { fail } from "../utils/serviceError.util";

const backend_url = import.meta.env.VITE_API_URL;

//Create
export const createEmployee = async (employeeTocreate) => {
  try {
    const response = await axios.post(`${backend_url}/Employee/employee`, employeeTocreate, { withCredentials: true });
    return { success: true, employeeAdded: response.data };
  } catch (error) {
    return fail(error);
  }
};

export const createContractS = async (contractToCreate) => {
  try {
    const response = await axios.post(`${backend_url}/Contract`, contractToCreate, { withCredentials: true });
    return { success: true, contractCreated: response.data };
  } catch (error) {
    return fail(error);
  }
};

// Attributions de contrats (admin, direction, secrétariat)
// Une attribution : { empCode, firstName, lastName, contractCode, jobTitle, department, grantedRole,
//   realStartingDate, realEndDate, realSalary, assignedAt, assignedByCode, status }
export const getAssignmentsS = async (empCode) => {
  try {
    const url = empCode ? `${backend_url}/Employee/${empCode}/contracts` : `${backend_url}/Employee/contracts`;
    const response = await axios.get(url, { withCredentials: true });
    return { success: true, assignments: response.data };
  } catch (error) {
    return fail(error, "Impossible de charger les attributions.");
  }
};

// Attribuer : { contractCode, realStartingDate, realEndDate?, realSalary } ; 409 CONTRACT_OVERLAP si chevauchement
export const assignContractS = async (empCode, assignment) => {
  try {
    const response = await axios.post(`${backend_url}/Employee/${empCode}/contracts`, assignment, {
      withCredentials: true,
    });
    return { success: true, assignment: response.data };
  } catch (error) {
    return fail(error, "Impossible d'attribuer ce contrat.");
  }
};

// Fin anticipée (démission, renvoi) : ne fait que raccourcir le contrat
export const endAssignmentS = async (empCode, contractCode, realEndDate) => {
  try {
    const response = await axios.put(
      `${backend_url}/Employee/${empCode}/contracts/${contractCode}/end`,
      { realEndDate },
      { withCredentials: true },
    );
    return { success: true, assignment: response.data };
  } catch (error) {
    return fail(error, "Impossible de terminer ce contrat.");
  }
};

//Read
export const getEmployeeS = async (code) => {
  try {
    const response = await axios.get(`${backend_url}/Employee/employee/${code}`, { withCredentials: true });
    return response.data;
  } catch (error) {
    if (error.response) {
      return {
        success: false,
        message: error.response.data[""]?.[0] || error.response?.data?.message,
      };
    }

    return { success: false, message: "Impossible de contacter le serveur" };
  }
};

export const getEmployeesS = async () => {
  try {
    const response = await axios.get(`${backend_url}/Employee/employees`, { withCredentials: true });
    return response.data;
  } catch (error) {
    if (error.response) {
      return {
        success: false,
        message: error.response.data.message,
      };
    }

    return { success: false, message: "Impossible de contacter le serveur" };
  }
};

export const getContractsS = async () => {
  try {
    const response = await axios.get(`${backend_url}/Contract`, { withCredentials: true });
    return { success: true, contracts: response.data };
  } catch (error) {
    return fail(error);
  }
};

//Update
// Suspend ou réactive le compte d'un employé (admin ; un compte admin ne peut pas être suspendu)
// Succès : { success, employee }
export const suspendEmployeeS = async (code, isSuspended) => {
  try {
    const response = await axios.put(
      `${backend_url}/Employee/suspend`,
      { code, isSuspended },
      { withCredentials: true },
    );
    return { success: true, employee: response.data };
  } catch (error) {
    return fail(error, "Impossible de modifier l'état du compte.");
  }
};

//Delete
