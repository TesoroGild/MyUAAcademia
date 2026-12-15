import axios from "axios";
import { fail } from "../utils/serviceError.util";

const backend_url = import.meta.env.VITE_API_URL;

// L'API et la base répondent-elles ? 200 { success: true, message } ; 503 { success: false, message } sinon.
// Chaque essai est coupé après 20 s : sur l'hébergement gratuit, la requête peut rester bloquée pendant le réveil.
export const checkHealthS = async () => {
  try {
    const response = await axios.get(`${backend_url}/health`, { timeout: 20000 });
    return { success: true, message: response.data?.message };
  } catch (error) {
    return fail(error, "Le serveur ne répond pas.");
  }
};
