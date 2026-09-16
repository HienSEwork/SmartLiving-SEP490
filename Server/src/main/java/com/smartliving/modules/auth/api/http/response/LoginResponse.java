package com.smartliving.modules.auth.api.http.response;

public record LoginResponse(String accessToken, String userId, String displayName, String role) {}
