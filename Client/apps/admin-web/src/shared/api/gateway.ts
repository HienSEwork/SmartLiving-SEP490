// Single base URL for every HTTP call of the web client.
// The client talks ONLY to the SmartLiving API Gateway (YARP, :8088). The Core API and the AI System
// reject requests that do not come through the gateway, so never point this at :8080 or :8000.

/** Core API routes through the gateway, e.g. `${GATEWAY_API_URL}/auth/login`. */
export const GATEWAY_API_URL: string = import.meta.env.VITE_API_URL ?? "http://localhost:8088/api/v1";
