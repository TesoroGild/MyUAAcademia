import { useEffect } from "react";
import { useLocation } from "react-router-dom";
import { analyticsCode, loadAnalytics, trackPageView } from "../utils/analytics.util";

// Compte une visite à chaque changement de page. Le script GoatCounter ne voit que le premier
// chargement : dans une application React, la navigation ne recharge pas la page.
const PageViewTracker = ({ code = analyticsCode() }) => {
  const { pathname } = useLocation();

  useEffect(() => {
    loadAnalytics(code);
  }, [code]);

  useEffect(() => {
    if (code) trackPageView(pathname);
  }, [code, pathname]);

  return null;
};

export default PageViewTracker;
