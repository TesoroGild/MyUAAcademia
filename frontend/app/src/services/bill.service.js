import axios from "axios";
import { fail } from "../utils/serviceError.util";

const backend_url = import.meta.env.VITE_API_URL;

// Phase 2 : renvoie encore les données brutes en cas de succès
export const getStudentBillsS = async (permanentCode) => {
  try {
    const response = await axios.get(`${backend_url}/Bill/bills/${permanentCode}`, { withCredentials: true });
    return response.data;
  } catch (error) {
    return fail(error);
  }
};

export const payBill = async (billToPay) => {
  try {
    const response = await axios.put(`${backend_url}/Bill/pay`, billToPay, { withCredentials: true });
    return { success: true, message: response.data?.message };
  } catch (error) {
    return fail(error);
  }
};
